using System.Diagnostics;
using System.Runtime.InteropServices;
using NetAnalyzer.Agent.Services;
using NetAnalyzer.Agent.State;
using NetAnalyzer.Agent.Web;

var builder = WebApplication.CreateBuilder(args);

// Configuration
var port = builder.Configuration.GetValue<int>("Agent:Port", 9400);
var openBrowser = builder.Configuration.GetValue<bool>("Agent:OpenBrowser", true);

// Configure Kestrel to listen on the configured port
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(port);
});

// Register shared services
builder.Services.AddSingleton<StateCache>();
builder.Services.AddSingleton<ProcessResolver>();
builder.Services.AddSingleton<IpLookupService>();

// Register background workers
builder.Services.AddHostedService<NicMonitorService>();
builder.Services.AddHostedService<SocketEnumerator>();
builder.Services.AddHostedService<EtwTrafficMonitor>();

var app = builder.Build();

// Enable WebSockets
app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(30)
});

// Serve static files (React UI) from wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

// Map WebSocket endpoint
app.MapWebSocketEndpoint();

// IP info lookup endpoint
app.MapGet("/api/ip-info/{ip}", async (string ip, IpLookupService lookup) =>
{
    var info = await lookup.LookupAsync(ip);
    return Results.Ok(info);
});

// Fallback: serve index.html for SPA routing
app.MapFallbackToFile("index.html");

// Auto-open browser
if (openBrowser && !args.Contains("--no-browser"))
{
    _ = Task.Run(async () =>
    {
        await Task.Delay(1500); // Wait for server to start
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = $"http://localhost:{port}",
                    UseShellExecute = true
                });
            }
        }
        catch { /* Browser launch is best-effort */ }
    });
}

var isElevated = new System.Security.Principal.WindowsPrincipal(
    System.Security.Principal.WindowsIdentity.GetCurrent())
    .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);

Console.WriteLine($"");
Console.WriteLine($"  Net Analyzer Agent v0.1.0");
Console.WriteLine($"  Dashboard: http://localhost:{port}");
Console.WriteLine($"  WebSocket: ws://localhost:{port}/ws");
Console.WriteLine($"  Elevated:  {(isElevated ? "Yes (ETW active)" : "No (run as Admin for traffic attribution)")}");
Console.WriteLine($"  Press Ctrl+C to stop.");
Console.WriteLine($"");

app.Run();
