using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using NetAnalyzer.Agent.State;

namespace NetAnalyzer.Agent.Web;

public static class WebSocketHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public static void MapWebSocketEndpoint(this WebApplication app)
    {
        app.Map("/ws", async (HttpContext context, StateCache cache) =>
        {
            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = 400;
                await context.Response.WriteAsync("WebSocket connections only");
                return;
            }

            using var ws = await context.WebSockets.AcceptWebSocketAsync();
            var logger = context.RequestServices.GetRequiredService<ILogger<StateCache>>();
            logger.LogInformation("WebSocket client connected from {Remote}", context.Connection.RemoteIpAddress);

            try
            {
                // Push loop: send snapshots at ~10 FPS
                var pushInterval = TimeSpan.FromMilliseconds(100);
                
                while (ws.State == WebSocketState.Open)
                {
                    var snapshot = cache.GetSnapshot();
                    var json = JsonSerializer.SerializeToUtf8Bytes(snapshot, JsonOptions);
                    
                    await ws.SendAsync(
                        new ArraySegment<byte>(json),
                        WebSocketMessageType.Text,
                        endOfMessage: true,
                        CancellationToken.None);

                    await Task.Delay(pushInterval);
                }
            }
            catch (WebSocketException)
            {
                // Client disconnected
            }
            finally
            {
                logger.LogInformation("WebSocket client disconnected");
                if (ws.State == WebSocketState.Open || ws.State == WebSocketState.CloseReceived)
                {
                    await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Server closing", CancellationToken.None);
                }
            }
        });
    }
}
