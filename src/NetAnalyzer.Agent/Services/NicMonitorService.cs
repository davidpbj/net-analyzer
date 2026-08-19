using System.Runtime.InteropServices;
using NetAnalyzer.Agent.Interop;
using NetAnalyzer.Agent.State;

namespace NetAnalyzer.Agent.Services;

public sealed class NicMonitorService : BackgroundService
{
    private readonly StateCache _cache;
    private readonly ILogger<NicMonitorService> _logger;
    private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(2);
    
    // Previous readings for delta calculation
    private readonly Dictionary<uint, (ulong InOctets, ulong OutOctets, DateTime Timestamp)> _previous = new();

    public NicMonitorService(StateCache cache, ILogger<NicMonitorService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("NIC Monitor started, polling every {Interval}s", _pollInterval.TotalSeconds);
        
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                PollAdapters();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error polling NIC adapters");
            }
            
            await Task.Delay(_pollInterval, stoppingToken);
        }
    }

    private void PollAdapters()
    {
        int result = IpHlpApi.GetIfTable2(out IntPtr pTable);
        if (result != IpHlpApi.NO_ERROR)
        {
            _logger.LogWarning("GetIfTable2 failed with error {Error}", result);
            return;
        }

        try
        {
            var now = DateTime.UtcNow;
            int numEntries = Marshal.ReadInt32(pTable);
            var rowSize = Marshal.SizeOf<MIB_IF_ROW2>();
            var snapshots = new List<AdapterSnapshot>();

            for (int i = 0; i < numEntries; i++)
            {
                var rowPtr = IntPtr.Add(pTable, 8 + (i * rowSize)); // 8 = sizeof(DWORD NumEntries) + padding
                var row = Marshal.PtrToStructure<MIB_IF_ROW2>(rowPtr);

                // Skip loopback (type 24), tunnel (type 131), and non-operational adapters
                if (row.Type == 24 || row.Type == 131)
                    continue;
                if (row.OperStatus != 1) // IfOperStatusUp = 1
                    continue;

                double inRate = 0, outRate = 0;
                double txUtil = 0, rxUtil = 0;

                if (_previous.TryGetValue(row.InterfaceIndex, out var prev))
                {
                    var elapsed = (now - prev.Timestamp).TotalSeconds;
                    if (elapsed > 0)
                    {
                        inRate = (row.InOctets - prev.InOctets) / elapsed;
                        outRate = (row.OutOctets - prev.OutOctets) / elapsed;
                        
                        // Handle counter wraps
                        if (inRate < 0) inRate = 0;
                        if (outRate < 0) outRate = 0;

                        // Calculate utilization percentage
                        if (row.ReceiveLinkSpeed > 0)
                            rxUtil = (inRate * 8 / row.ReceiveLinkSpeed) * 100;
                        if (row.TransmitLinkSpeed > 0)
                            txUtil = (outRate * 8 / row.TransmitLinkSpeed) * 100;
                    }
                }

                _previous[row.InterfaceIndex] = (row.InOctets, row.OutOctets, now);

                snapshots.Add(new AdapterSnapshot
                {
                    InterfaceIndex = row.InterfaceIndex,
                    Name = row.Alias ?? $"Adapter {row.InterfaceIndex}",
                    Description = row.Description ?? "",
                    OperStatus = row.OperStatus == 1 ? "Up" : "Down",
                    InOctets = row.InOctets,
                    OutOctets = row.OutOctets,
                    InBytesPerSec = Math.Round(inRate, 2),
                    OutBytesPerSec = Math.Round(outRate, 2),
                    TransmitLinkSpeed = row.TransmitLinkSpeed,
                    ReceiveLinkSpeed = row.ReceiveLinkSpeed,
                    TransmitUtilization = Math.Round(txUtil, 2),
                    ReceiveUtilization = Math.Round(rxUtil, 2)
                });
            }

            _cache.UpdateAdapters(snapshots);
            
            // Record throughput history sample
            var totalIn = snapshots.Sum(a => a.InBytesPerSec);
            var totalOut = snapshots.Sum(a => a.OutBytesPerSec);
            _cache.RecordThroughputSample(totalIn, totalOut);
        }
        finally
        {
            IpHlpApi.FreeMibTable(pTable);
        }
    }
}
