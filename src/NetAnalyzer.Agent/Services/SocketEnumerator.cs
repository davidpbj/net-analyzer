using System.Runtime.InteropServices;
using NetAnalyzer.Agent.Interop;
using NetAnalyzer.Agent.State;

namespace NetAnalyzer.Agent.Services;

public sealed class SocketEnumerator : BackgroundService
{
    private readonly StateCache _cache;
    private readonly ProcessResolver _processResolver;
    private readonly ILogger<SocketEnumerator> _logger;
    private readonly TimeSpan _pollInterval = TimeSpan.FromMilliseconds(1500);

    public SocketEnumerator(StateCache cache, ProcessResolver processResolver, ILogger<SocketEnumerator> logger)
    {
        _cache = cache;
        _processResolver = processResolver;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Socket Enumerator started, polling every {Interval}ms", _pollInterval.TotalMilliseconds);
        
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var connections = new List<ConnectionSnapshot>();
                connections.AddRange(GetTcpConnections());
                connections.AddRange(GetUdpEndpoints());
                _cache.ReplaceConnections(connections);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enumerating sockets");
            }
            
            await Task.Delay(_pollInterval, stoppingToken);
        }
    }

    private List<ConnectionSnapshot> GetTcpConnections()
    {
        var connections = new List<ConnectionSnapshot>();
        int bufferSize = 0;
        
        // First call to get required buffer size
        int result = IpHlpApi.GetExtendedTcpTable(
            IntPtr.Zero, ref bufferSize, true,
            IpHlpApi.AF_INET, TcpTableClass.TCP_TABLE_OWNER_PID_ALL);

        if (result != IpHlpApi.ERROR_INSUFFICIENT_BUFFER)
            return connections;

        IntPtr pTable = Marshal.AllocHGlobal(bufferSize);
        try
        {
            result = IpHlpApi.GetExtendedTcpTable(
                pTable, ref bufferSize, true,
                IpHlpApi.AF_INET, TcpTableClass.TCP_TABLE_OWNER_PID_ALL);

            if (result != IpHlpApi.NO_ERROR)
                return connections;

            int numEntries = Marshal.ReadInt32(pTable);
            var rowSize = Marshal.SizeOf<MIB_TCPROW_OWNER_PID>();

            for (int i = 0; i < numEntries; i++)
            {
                var rowPtr = IntPtr.Add(pTable, 4 + (i * rowSize));
                var row = Marshal.PtrToStructure<MIB_TCPROW_OWNER_PID>(rowPtr);

                var localAddr = NativeHelpers.ConvertIpAddress(row.LocalAddr);
                var localPort = NativeHelpers.ConvertPort(row.LocalPort);
                var remoteAddr = NativeHelpers.ConvertIpAddress(row.RemoteAddr);
                var remotePort = NativeHelpers.ConvertPort(row.RemotePort);
                var state = ((TcpState)row.State).ToString();
                var (processName, processPath) = _processResolver.Resolve(row.OwningPid);

                connections.Add(new ConnectionSnapshot
                {
                    Id = $"TCP:{localAddr}:{localPort}-{remoteAddr}:{remotePort}-{row.OwningPid}",
                    Protocol = "TCP",
                    LocalAddress = localAddr,
                    LocalPort = localPort,
                    RemoteAddress = remoteAddr,
                    RemotePort = remotePort,
                    State = state,
                    Pid = row.OwningPid,
                    ProcessName = processName,
                    ProcessPath = processPath
                });
            }
        }
        finally
        {
            Marshal.FreeHGlobal(pTable);
        }

        return connections;
    }

    private List<ConnectionSnapshot> GetUdpEndpoints()
    {
        var endpoints = new List<ConnectionSnapshot>();
        int bufferSize = 0;

        int result = IpHlpApi.GetExtendedUdpTable(
            IntPtr.Zero, ref bufferSize, true,
            IpHlpApi.AF_INET, UdpTableClass.UDP_TABLE_OWNER_PID);

        if (result != IpHlpApi.ERROR_INSUFFICIENT_BUFFER)
            return endpoints;

        IntPtr pTable = Marshal.AllocHGlobal(bufferSize);
        try
        {
            result = IpHlpApi.GetExtendedUdpTable(
                pTable, ref bufferSize, true,
                IpHlpApi.AF_INET, UdpTableClass.UDP_TABLE_OWNER_PID);

            if (result != IpHlpApi.NO_ERROR)
                return endpoints;

            int numEntries = Marshal.ReadInt32(pTable);
            var rowSize = Marshal.SizeOf<MIB_UDPROW_OWNER_PID>();

            for (int i = 0; i < numEntries; i++)
            {
                var rowPtr = IntPtr.Add(pTable, 4 + (i * rowSize));
                var row = Marshal.PtrToStructure<MIB_UDPROW_OWNER_PID>(rowPtr);

                var localAddr = NativeHelpers.ConvertIpAddress(row.LocalAddr);
                var localPort = NativeHelpers.ConvertPort(row.LocalPort);
                var (processName, processPath) = _processResolver.Resolve(row.OwningPid);

                endpoints.Add(new ConnectionSnapshot
                {
                    Id = $"UDP:{localAddr}:{localPort}-{row.OwningPid}",
                    Protocol = "UDP",
                    LocalAddress = localAddr,
                    LocalPort = localPort,
                    RemoteAddress = "*",
                    RemotePort = 0,
                    State = "LISTENING",
                    Pid = row.OwningPid,
                    ProcessName = processName,
                    ProcessPath = processPath
                });
            }
        }
        finally
        {
            Marshal.FreeHGlobal(pTable);
        }

        return endpoints;
    }
}
