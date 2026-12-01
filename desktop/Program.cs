using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Windows.Forms;
using BeamDeck.Desktop.Services;
using BeamDeck.Desktop.UI;

const int Port = 5177;
var sessionToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

static X509Certificate2 CreateSelfSignedCert()
{
    using var rsa = RSA.Create(2048);
    var req = new CertificateRequest("CN=BeamDeck", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(5));
    return X509CertificateLoader.LoadPkcs12(cert.Export(X509ContentType.Pfx), (string?)null);
}

var pptBridge = new PowerPointBridge();
var wsHub = new WebSocketHub(pptBridge);

var builder = WebApplication.CreateBuilder(args);
var serverCert = CreateSelfSignedCert();
builder.WebHost.ConfigureKestrel(options =>
{
    options.Listen(IPAddress.Any, Port, listenOptions =>
    {
        listenOptions.UseHttps(serverCert);
    });
    options.Listen(IPAddress.Any, Port + 1);
});

var app = builder.Build();
app.UseWebSockets();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "ok",
    machine = Environment.MachineName,
    version = "1.0.0"
}));

app.MapGet("/api/slides/{index:int}.png", (int index, HttpContext ctx) =>
{
    var token = ctx.Request.Query["token"].ToString();
    if (!string.Equals(token, sessionToken, StringComparison.Ordinal))
        return Results.Unauthorized();

    var path = pptBridge.EnsureSlideImage(index);
    if (path is null || !File.Exists(path))
        return Results.NotFound();

    return Results.File(path, "image/png");
});

app.Map("/ws", async (HttpContext ctx) =>
{
    if (!ctx.WebSockets.IsWebSocketRequest)
    {
        ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    var token = ctx.Request.Query["token"].ToString();
    if (!string.Equals(token, sessionToken, StringComparison.Ordinal))
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }

    using var socket = await ctx.WebSockets.AcceptWebSocketAsync();
    await wsHub.HandleClientAsync(socket, ctx.RequestAborted);
});

using var cts = new CancellationTokenSource();

// Background state sync loop (broadcasts active PowerPoint slide/notes changes)
_ = Task.Run(async () =>
{
    while (!cts.Token.IsCancellationRequested)
    {
        if (wsHub.ConnectedCount > 0)
            await wsHub.BroadcastStateAsync(cts.Token);

        await Task.Delay(500, cts.Token);
    }
}, cts.Token);

// Start embedded Kestrel web/WebSocket server
_ = app.RunAsync(cts.Token);

// Run WinForms System Tray on the main STA thread
ApplicationConfiguration.Initialize();
using var trayContext = new TrayApplicationContext(sessionToken, Port, wsHub, pptBridge);
Application.Run(trayContext);

cts.Cancel();
