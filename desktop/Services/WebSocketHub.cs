using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace BeamDeck.Desktop.Services;

public sealed class WebSocketHub
{
    private readonly ConcurrentDictionary<string, WebSocket> _clients = new();
    private readonly PowerPointBridge _ppt;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public WebSocketHub(PowerPointBridge ppt)
    {
        _ppt = ppt;
    }

    public int ConnectedCount => _clients.Count;

    public async Task HandleClientAsync(WebSocket socket, CancellationToken ct)
    {
        var id = Guid.NewGuid().ToString("N");
        _clients[id] = socket;

        try
        {
            await SendStateAsync(socket, ct);

            var buffer = new byte[4096];
            while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                var result = await socket.ReceiveAsync(buffer, ct);
                if (result.MessageType == WebSocketMessageType.Close)
                    break;

                var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                HandleCommand(json);
                await BroadcastStateAsync(ct);
            }
        }
        catch
        {
            // Client disconnected
        }
        finally
        {
            _clients.TryRemove(id, out _);
            if (socket.State == WebSocketState.Open)
            {
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None);
            }
        }
    }

    public async Task BroadcastStateAsync(CancellationToken ct = default)
    {
        var state = _ppt.GetState();
        var payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(state, JsonOptions));

        foreach (var (id, ws) in _clients)
        {
            if (ws.State != WebSocketState.Open)
            {
                _clients.TryRemove(id, out _);
                continue;
            }

            try
            {
                await ws.SendAsync(payload, WebSocketMessageType.Text, true, ct);
            }
            catch
            {
                _clients.TryRemove(id, out _);
            }
        }
    }

    private async Task SendStateAsync(WebSocket ws, CancellationToken ct)
    {
        var state = _ppt.GetState();
        var payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(state, JsonOptions));
        await ws.SendAsync(payload, WebSocketMessageType.Text, true, ct);
    }

    private void HandleCommand(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!root.TryGetProperty("action", out var actionProp))
                return;

            var action = actionProp.GetString() ?? string.Empty;
            int? slide = root.TryGetProperty("slide", out var s) && s.TryGetInt32(out var sv) ? sv : null;
            int dx = root.TryGetProperty("dx", out var dxp) && dxp.TryGetInt32(out var dxv) ? dxv : 0;
            int dy = root.TryGetProperty("dy", out var dyp) && dyp.TryGetInt32(out var dyv) ? dyv : 0;
            bool? active = root.TryGetProperty("active", out var ap) ? ap.GetBoolean() : null;
            int? size = root.TryGetProperty("size", out var sz) && sz.TryGetInt32(out var szv) ? szv : null;

            _ppt.ExecuteCommand(action, slide, dx, dy, active, size);
        }
        catch
        {
            // Malformed command ignored
        }
    }
}
