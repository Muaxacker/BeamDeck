using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using BeamDeck.Desktop.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace BeamDeck.Desktop.Tests;

public class WebSocketHubIntegrationTests
{
    private sealed class FakePresentationController : IPresentationController
    {
        public PresentationState State { get; set; } = new()
        {
            FileName = "TestDeck.pptx",
            InSlideshow = true,
            CurrentSlide = 1,
            TotalSlides = 10
        };

        public List<string> DisconnectedClients { get; } = new();
        public int InactivityChecks { get; private set; }

        public Task<PresentationState> GetStateAsync(CancellationToken ct = default) =>
            Task.FromResult(State);

        public Task<CommandResult> ExecuteCommandAsync(string clientId, CommandRequest request, CancellationToken ct = default)
        {
            if (request.Action == "next")
            {
                State = State with { CurrentSlide = State.CurrentSlide + 1 };
                return Task.FromResult(CommandResult.Ok(request.CommandId, "Next slide."));
            }
            if (request.Action == "laserToggle")
            {
                State = State with { LaserActive = request.Active ?? !State.LaserActive };
                return Task.FromResult(CommandResult.Ok(request.CommandId, "Laser toggled."));
            }
            return Task.FromResult(CommandResult.Ok(request.CommandId, "OK"));
        }

        public Task<string?> EnsureSlideImageAsync(int index, CancellationToken ct = default) =>
            Task.FromResult<string?>(null);

        public void OnClientDisconnected(string clientId)
        {
            lock (DisconnectedClients)
                DisconnectedClients.Add(clientId);
            State = State with { LaserActive = false };
        }

        public void CheckLaserInactivity() => InactivityChecks++;
    }

    private static async Task<(WebApplication App, int Port)> StartTestServerAsync(WebSocketHub hub, PairingService pairing)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var app = builder.Build();
        app.UseWebSockets();
        app.Map("/ws", async ctx =>
        {
            if (!pairing.ValidateToken(ctx.Request.Query["token"].ToString()))
            {
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }
            using var ws = await ctx.WebSockets.AcceptWebSocketAsync();
            await hub.HandleClientAsync(ws, ctx.RequestAborted);
        });
        await app.StartAsync();
        var address = app.Urls.First();
        var port = new Uri(address).Port;
        return (app, port);
    }

    [Fact]
    public async Task UnauthorizedClient_IsRejectedWith401()
    {
        var fake = new FakePresentationController();
        var hub = new WebSocketHub(fake);
        var pairing = new PairingService("secret-token-123456");
        var (app, port) = await StartTestServerAsync(hub, pairing);
        try
        {
            using var client = new ClientWebSocket();
            await Assert.ThrowsAsync<WebSocketException>(() =>
                client.ConnectAsync(new Uri($"ws://127.0.0.1:{port}/ws?token=wrong"), CancellationToken.None));
        }
        finally
        {
            await app.StopAsync();
        }
    }

    [Fact]
    public async Task MultipleClients_FragmentedCommand_AndLaserDisconnectCleanup()
    {
        var fake = new FakePresentationController();
        var hub = new WebSocketHub(fake);
        var pairing = new PairingService("secret-token-123456");
        var (app, port) = await StartTestServerAsync(hub, pairing);
        try
        {
            using var c1 = new ClientWebSocket();
            using var c2 = new ClientWebSocket();
            await c1.ConnectAsync(new Uri($"ws://127.0.0.1:{port}/ws?token=secret-token-123456"), CancellationToken.None);
            await c2.ConnectAsync(new Uri($"ws://127.0.0.1:{port}/ws?token=secret-token-123456"), CancellationToken.None);

            // Drain initial state messages
            var buf = new byte[4096];
            await c1.ReceiveAsync(buf, CancellationToken.None);
            await c2.ReceiveAsync(buf, CancellationToken.None);

            // Send fragmented JSON command from c1
            var cmdBytes = Encoding.UTF8.GetBytes("""{"commandId":"cmd-1","action":"laserToggle","active":true}""");
            var half = cmdBytes.Length / 2;
            await c1.SendAsync(cmdBytes.AsMemory(0, half), WebSocketMessageType.Text, endOfMessage: false, CancellationToken.None);
            await c1.SendAsync(cmdBytes.AsMemory(half), WebSocketMessageType.Text, endOfMessage: true, CancellationToken.None);

            // Verify command_result acknowledgement received by c1
            var ackRes = await c1.ReceiveAsync(buf, CancellationToken.None);
            var ackJson = Encoding.UTF8.GetString(buf, 0, ackRes.Count);
            using var ackDoc = JsonDocument.Parse(ackJson);
            Assert.Equal("command_result", ackDoc.RootElement.GetProperty("type").GetString());
            Assert.Equal("cmd-1", ackDoc.RootElement.GetProperty("commandId").GetString());
            Assert.True(ackDoc.RootElement.GetProperty("success").GetBoolean());
            Assert.True(fake.State.LaserActive);

            // Disconnect c1 and verify laser resets cleanly
            await c1.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None);
            await Task.Delay(150);
            Assert.False(fake.State.LaserActive);
            Assert.Single(fake.DisconnectedClients);

            // Reject binary message on c2 (drain any pending broadcast frames until Close)
            await c2.SendAsync(new byte[] { 1, 2, 3 }, WebSocketMessageType.Binary, true, CancellationToken.None);
            WebSocketReceiveResult closeRes;
            do
            {
                closeRes = await c2.ReceiveAsync(buf, CancellationToken.None);
            } while (closeRes.MessageType != WebSocketMessageType.Close);
            Assert.Equal(WebSocketMessageType.Close, closeRes.MessageType);
        }
        finally
        {
            await app.StopAsync();
        }
    }
}
