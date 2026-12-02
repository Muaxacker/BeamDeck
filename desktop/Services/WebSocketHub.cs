using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace BeamDeck.Desktop.Services;

public sealed class WebSocketHub
{
    private sealed class ClientSession : IDisposable
    {
        public string Id { get; }
        public WebSocket Socket { get; }
        public SemaphoreSlim SendLock { get; } = new(1, 1);
        private readonly Queue<DateTimeOffset> _commandTimestamps = new();

        public ClientSession(string id, WebSocket socket)
        {
            Id = id;
            Socket = socket;
        }

        public bool TryConsumeRateLimit(int maxPerSecond)
        {
            var now = DateTimeOffset.UtcNow;
            lock (_commandTimestamps)
            {
                while (_commandTimestamps.Count > 0 && (now - _commandTimestamps.Peek()).TotalSeconds >= 1.0)
                    _commandTimestamps.Dequeue();

                if (_commandTimestamps.Count >= maxPerSecond)
                    return false;

                _commandTimestamps.Enqueue(now);
                return true;
            }
        }

        public async Task<bool> SendBytesAsync(ReadOnlyMemory<byte> payload, CancellationToken ct)
        {
            if (Socket.State != WebSocketState.Open)
                return false;

            await SendLock.WaitAsync(ct);
            try
            {
                if (Socket.State != WebSocketState.Open)
                    return false;

                await Socket.SendAsync(payload, WebSocketMessageType.Text, true, ct);
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                SendLock.Release();
            }
        }

        public void Dispose()
        {
            SendLock.Dispose();
        }
    }

    private readonly ConcurrentDictionary<string, ClientSession> _clients = new();
    private readonly IPresentationController _ppt;
    private readonly object _stateLock = new();
    private PresentationState? _lastBroadcastState;
    private DateTimeOffset _lastBroadcastAt = DateTimeOffset.MinValue;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public WebSocketHub(IPresentationController ppt)
    {
        _ppt = ppt;
    }

    public int ConnectedCount => _clients.Count;

    public async Task HandleClientAsync(WebSocket socket, CancellationToken ct)
    {
        if (_clients.Count >= AppConfig.MaxConnectedClients)
        {
            AppLogger.Warn("WebSocket", "Connection rejected: maximum client limit reached.");
            await socket.CloseAsync(WebSocketCloseStatus.PolicyViolation, "Too many connected clients", CancellationToken.None);
            return;
        }

        var id = Guid.NewGuid().ToString("N")[..8];
        var session = new ClientSession(id, socket);
        _clients[id] = session;
        AppLogger.Info("WebSocket", $"Client {id} connected (total={_clients.Count}).");

        try
        {
            var initialState = await _ppt.GetStateAsync(ct);
            var initialPayload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(initialState, JsonOptions));
            await session.SendBytesAsync(initialPayload, ct);

            while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                var message = await ReceiveFullTextMessageAsync(socket, AppConfig.MaxWebSocketMessageBytes, ct);
                if (message.Closed)
                    break;

                if (message.ErrorStatus is { } status)
                {
                    AppLogger.Warn("WebSocket", $"Closing client {id}: {message.ErrorReason}");
                    await socket.CloseAsync(status, message.ErrorReason, CancellationToken.None);
                    break;
                }

                if (!session.TryConsumeRateLimit(AppConfig.MaxCommandsPerSecond))
                {
                    var throttled = CommandResult.Fail(null, "Rate limit exceeded.");
                    var throttledBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(throttled, JsonOptions));
                    await session.SendBytesAsync(throttledBytes, ct);
                    continue;
                }

                if (!CommandValidator.TryParseAndValidate(message.Text!, out var request, out var validationError))
                {
                    var invalid = CommandResult.Fail(null, validationError);
                    var invalidBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(invalid, JsonOptions));
                    await session.SendBytesAsync(invalidBytes, ct);
                    continue;
                }

                var result = await _ppt.ExecuteCommandAsync(id, request!, ct);
                var resultBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(result, JsonOptions));
                await session.SendBytesAsync(resultBytes, ct);

                if (request!.Action != "laserMove")
                    await BroadcastStateAsync(force: true, ct);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown
        }
        catch (WebSocketException ex)
        {
            AppLogger.Warn("WebSocket", $"Client {id} WebSocket error: {ex.Message}");
        }
        catch (Exception ex)
        {
            AppLogger.Error("WebSocket", $"Unexpected error for client {id}.", ex);
        }
        finally
        {
            if (_clients.TryRemove(id, out var removed))
            {
                _ppt.OnClientDisconnected(id);
                removed.Dispose();
                AppLogger.Info("WebSocket", $"Client {id} disconnected (total={_clients.Count}).");
            }

            if (socket.State == WebSocketState.CloseReceived)
            {
                try
                {
                    await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None);
                }
                catch { }
            }
            else if (socket.State == WebSocketState.Open)
            {
                try
                {
                    await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None);
                }
                catch { }
            }
        }
    }

    public async Task BroadcastStateAsync(bool force = false, CancellationToken ct = default)
    {
        _ppt.CheckLaserInactivity();
        var state = await _ppt.GetStateAsync(ct);

        lock (_stateLock)
        {
            var elapsed = DateTimeOffset.UtcNow - _lastBroadcastAt;
            if (!force && _lastBroadcastState == state && elapsed < AppConfig.PeriodicBroadcastInterval)
                return;

            _lastBroadcastState = state;
            _lastBroadcastAt = DateTimeOffset.UtcNow;
        }

        var payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(state, JsonOptions));
        foreach (var (id, session) in _clients)
        {
            var ok = await session.SendBytesAsync(payload, ct);
            if (!ok && _clients.TryRemove(id, out var dead))
            {
                _ppt.OnClientDisconnected(id);
                dead.Dispose();
            }
        }
    }

    public async Task DisconnectAllAsync()
    {
        foreach (var (id, session) in _clients)
        {
            if (_clients.TryRemove(id, out _))
            {
                _ppt.OnClientDisconnected(id);
                if (session.Socket.State == WebSocketState.Open)
                {
                    try
                    {
                        await session.Socket.CloseAsync(WebSocketCloseStatus.PolicyViolation, "Session revoked", CancellationToken.None);
                    }
                    catch { }
                }
                session.Dispose();
            }
        }
        AppLogger.Info("WebSocket", "All connected clients disconnected.");
    }

    private readonly record struct ReceiveOutcome(
        bool Closed,
        string? Text,
        WebSocketCloseStatus? ErrorStatus,
        string? ErrorReason);

    private static async Task<ReceiveOutcome> ReceiveFullTextMessageAsync(
        WebSocket socket,
        int maxBytes,
        CancellationToken ct)
    {
        var buffer = new byte[4096];
        using var ms = new MemoryStream();

        while (true)
        {
            var result = await socket.ReceiveAsync(buffer, ct);
            if (result.MessageType == WebSocketMessageType.Close)
                return new ReceiveOutcome(true, null, null, null);

            if (result.MessageType == WebSocketMessageType.Binary)
                return new ReceiveOutcome(false, null, WebSocketCloseStatus.InvalidMessageType, "Binary messages are not supported.");

            if (ms.Length + result.Count > maxBytes)
                return new ReceiveOutcome(false, null, WebSocketCloseStatus.MessageTooBig, "Message exceeds maximum size.");

            ms.Write(buffer, 0, result.Count);
            if (result.EndOfMessage)
                break;
        }

        return new ReceiveOutcome(false, Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length), null, null);
    }
}
