using System.Collections.Concurrent;

namespace NetAnalyzer.Agent.State;

public sealed class StateCache
{
    private readonly ConcurrentDictionary<uint, AdapterSnapshot> _adapters = new();
    private readonly ConcurrentDictionary<string, ConnectionSnapshot> _connections = new();
    private readonly ConcurrentDictionary<string, (long Sent, long Received)> _trafficCounters = new();
    private readonly ConcurrentDictionary<string, string> _directionMap = new(); // key: "pid:remoteAddr:remotePort" -> direction
    private readonly object _snapshotLock = new();
    private SystemSnapshot _latestSnapshot = new();
    
    // Ring buffer for throughput history (last ~4 min at 2s intervals)
    private readonly ThroughputSample[] _throughputHistory = new ThroughputSample[120];
    private int _throughputIndex = 0;
    private int _throughputCount = 0;
    
    public bool IsElevated { get; set; }
    public bool EtwActive { get; set; }

    public void UpdateAdapter(uint index, AdapterSnapshot snapshot)
    {
        _adapters.AddOrUpdate(index, snapshot, (_, _) => snapshot);
        RebuildSnapshot();
    }

    public void UpdateAdapters(IEnumerable<AdapterSnapshot> adapters)
    {
        _adapters.Clear();
        foreach (var adapter in adapters)
        {
            _adapters[adapter.InterfaceIndex] = adapter;
        }
        RebuildSnapshot();
    }

    public void ReplaceConnections(IEnumerable<ConnectionSnapshot> connections)
    {
        _connections.Clear();
        foreach (var conn in connections)
        {
            // Apply ETW traffic data if available
            if (_trafficCounters.TryGetValue(conn.Id, out var traffic))
            {
                conn.BytesSent = traffic.Sent;
                conn.BytesReceived = traffic.Received;
            }
            
            // Apply direction if known
            var dirKey = $"{conn.Pid}:{conn.RemoteAddress}:{conn.RemotePort}";
            if (_directionMap.TryGetValue(dirKey, out var direction))
            {
                conn.Direction = direction;
            }
            else if (conn.State == "LISTENING")
            {
                conn.Direction = "Listening";
            }
            else if (conn.State == "TIME_WAIT" || conn.State == "CLOSE_WAIT")
            {
                conn.Direction = "Unknown";
            }
            
            _connections[conn.Id] = conn;
        }
        RebuildSnapshot();
    }

    public void UpdateTrafficCounters(uint pid, string localAddr, ushort localPort, 
        string remoteAddr, ushort remotePort, long bytesSent, long bytesReceived)
    {
        // Match to connection ID pattern
        var tcpKey = $"TCP:{localAddr}:{localPort}-{remoteAddr}:{remotePort}-{pid}";
        _trafficCounters.AddOrUpdate(tcpKey,
            (bytesSent, bytesReceived),
            (_, existing) => (existing.Sent + bytesSent, existing.Received + bytesReceived));
    }

    public void SetConnectionDirection(uint pid, string remoteAddr, ushort remotePort, string direction)
    {
        var key = $"{pid}:{remoteAddr}:{remotePort}";
        _directionMap[key] = direction;
    }

    public void RecordThroughputSample(double inRate, double outRate)
    {
        var sample = new ThroughputSample
        {
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            InBytesPerSec = Math.Round(inRate, 2),
            OutBytesPerSec = Math.Round(outRate, 2)
        };
        
        lock (_snapshotLock)
        {
            _throughputHistory[_throughputIndex] = sample;
            _throughputIndex = (_throughputIndex + 1) % _throughputHistory.Length;
            if (_throughputCount < _throughputHistory.Length)
                _throughputCount++;
        }
    }

    public SystemSnapshot GetSnapshot()
    {
        lock (_snapshotLock)
        {
            return _latestSnapshot;
        }
    }

    private void RebuildSnapshot()
    {
        var adapters = _adapters.Values.ToList();
        var connections = _connections.Values.ToList();
        
        // Build process summaries
        var processSummaries = connections
            .GroupBy(c => new { c.ProcessName, c.Pid })
            .Select(g => new ProcessTrafficSummary
            {
                ProcessName = g.Key.ProcessName,
                Pid = g.Key.Pid,
                ConnectionCount = g.Count(),
                BytesSent = g.Sum(c => c.BytesSent),
                BytesReceived = g.Sum(c => c.BytesReceived)
            })
            .OrderByDescending(p => p.BytesSent + p.BytesReceived)
            .ThenByDescending(p => p.ConnectionCount)
            .ToList();
        
        // Get throughput history snapshot
        List<ThroughputSample> historySnapshot;
        lock (_snapshotLock)
        {
            historySnapshot = new List<ThroughputSample>(_throughputCount);
            for (int i = 0; i < _throughputCount; i++)
            {
                var idx = (_throughputIndex - _throughputCount + i + _throughputHistory.Length) % _throughputHistory.Length;
                if (_throughputHistory[idx] != null)
                    historySnapshot.Add(_throughputHistory[idx]);
            }
        }

        var snapshot = new SystemSnapshot
        {
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            Adapters = adapters,
            Connections = connections,
            TotalInBytesPerSec = adapters.Sum(a => a.InBytesPerSec),
            TotalOutBytesPerSec = adapters.Sum(a => a.OutBytesPerSec),
            TcpConnectionCount = connections.Count(c => c.Protocol == "TCP"),
            UdpEndpointCount = connections.Count(c => c.Protocol == "UDP"),
            ThroughputHistory = historySnapshot,
            ProcessSummaries = processSummaries,
            IsElevated = IsElevated,
            EtwActive = EtwActive
        };

        lock (_snapshotLock)
        {
            _latestSnapshot = snapshot;
        }
    }
}
