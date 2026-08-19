using System.Security.Principal;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Parsers.Kernel;
using Microsoft.Diagnostics.Tracing.Session;
using NetAnalyzer.Agent.State;

namespace NetAnalyzer.Agent.Services;

public sealed class EtwTrafficMonitor : BackgroundService
{
    private readonly StateCache _cache;
    private readonly ILogger<EtwTrafficMonitor> _logger;
    private TraceEventSession? _session;
    private const string SessionName = "NetAnalyzerKernel";

    public EtwTrafficMonitor(StateCache cache, ILogger<EtwTrafficMonitor> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var isElevated = new WindowsPrincipal(WindowsIdentity.GetCurrent())
            .IsInRole(WindowsBuiltInRole.Administrator);
        _cache.IsElevated = isElevated;

        if (!isElevated)
        {
            _logger.LogWarning("Not running as Administrator. ETW traffic monitoring is disabled. " +
                "Run as Administrator for per-connection byte counts and direction detection.");
            _cache.EtwActive = false;
            return;
        }

        _logger.LogInformation("Starting ETW traffic monitor (Kernel NetworkTCPIP provider)");

        try
        {
            // Clean up any stale session
            try { TraceEventSession.GetActiveSession(SessionName)?.Dispose(); } catch { }
            try { TraceEventSession.GetActiveSession(KernelTraceEventParser.KernelSessionName)?.Dispose(); } catch { }

            await Task.Run(() => RunEtwSession(stoppingToken), stoppingToken);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ETW traffic monitor failed");
            _cache.EtwActive = false;
        }
    }

    private void RunEtwSession(CancellationToken stoppingToken)
    {
        // Use the NT Kernel Logger session for kernel events
        using var session = new TraceEventSession(KernelTraceEventParser.KernelSessionName);
        _session = session;

        stoppingToken.Register(() =>
        {
            try { session.Stop(); } catch { }
        });

        // Enable kernel network tracing
        session.EnableKernelProvider(KernelTraceEventParser.Keywords.NetworkTCPIP);
        _cache.EtwActive = true;

        _logger.LogInformation("ETW kernel session active — capturing TCP/IP send/recv/connect/accept events");

        var source = session.Source;

        // === TCP Send — strongly typed, gives us byte count ===
        source.Kernel.TcpIpSend += data =>
        {
            if (stoppingToken.IsCancellationRequested) return;
            _cache.UpdateTrafficCounters(
                (uint)data.ProcessID,
                data.saddr.ToString(), (ushort)data.sport,
                data.daddr.ToString(), (ushort)data.dport,
                data.size, 0);
        };

        // === TCP Receive ===
        source.Kernel.TcpIpRecv += data =>
        {
            if (stoppingToken.IsCancellationRequested) return;
            // For Recv: saddr = remote sender, daddr = local receiver
            _cache.UpdateTrafficCounters(
                (uint)data.ProcessID,
                data.daddr.ToString(), (ushort)data.dport,
                data.saddr.ToString(), (ushort)data.sport,
                0, data.size);
        };

        // === TCP Connect — marks direction as Outbound ===
        source.Kernel.TcpIpConnect += data =>
        {
            if (stoppingToken.IsCancellationRequested) return;
            _cache.SetConnectionDirection(
                (uint)data.ProcessID,
                data.daddr.ToString(), (ushort)data.dport,
                "Outbound");
        };

        // === TCP Accept — marks direction as Inbound ===
        source.Kernel.TcpIpAccept += data =>
        {
            if (stoppingToken.IsCancellationRequested) return;
            _cache.SetConnectionDirection(
                (uint)data.ProcessID,
                data.saddr.ToString(), (ushort)data.sport,
                "Inbound");
        };

        // === IPv6 variants ===
        source.Kernel.TcpIpSendIPV6 += data =>
        {
            if (stoppingToken.IsCancellationRequested) return;
            _cache.UpdateTrafficCounters(
                (uint)data.ProcessID,
                data.saddr.ToString(), (ushort)data.sport,
                data.daddr.ToString(), (ushort)data.dport,
                data.size, 0);
        };

        source.Kernel.TcpIpRecvIPV6 += data =>
        {
            if (stoppingToken.IsCancellationRequested) return;
            _cache.UpdateTrafficCounters(
                (uint)data.ProcessID,
                data.daddr.ToString(), (ushort)data.dport,
                data.saddr.ToString(), (ushort)data.sport,
                0, data.size);
        };

        source.Kernel.TcpIpConnectIPV6 += data =>
        {
            if (stoppingToken.IsCancellationRequested) return;
            _cache.SetConnectionDirection(
                (uint)data.ProcessID,
                data.daddr.ToString(), (ushort)data.dport,
                "Outbound");
        };

        source.Kernel.TcpIpAcceptIPV6 += data =>
        {
            if (stoppingToken.IsCancellationRequested) return;
            _cache.SetConnectionDirection(
                (uint)data.ProcessID,
                data.saddr.ToString(), (ushort)data.sport,
                "Inbound");
        };

        // This blocks until the session is stopped
        source.Process();
        _cache.EtwActive = false;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping ETW traffic monitor");
        try { _session?.Stop(); } catch { }
        try { _session?.Dispose(); } catch { }
        await base.StopAsync(cancellationToken);
    }
}
