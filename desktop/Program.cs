using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Windows.Forms;
using BeamDeck.Desktop.Services;
using BeamDeck.Desktop.UI;

if (args.Length >= 2 && args[0] == "--capture-qr")
{
    ApplicationConfiguration.Initialize();
    using var form = new QrPairingForm("beamdeck-demo-token", 5177);
    form.StartPosition = FormStartPosition.Manual;
    form.Location = new System.Drawing.Point(-2000, -2000);
    form.Show();
    Application.DoEvents();
    using var bmp = new System.Drawing.Bitmap(form.Width, form.Height);
    form.DrawToBitmap(bmp, new System.Drawing.Rectangle(0, 0, form.Width, form.Height));
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[1]))!);
    bmp.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
    return;
}

const int HttpsPort = 5177;
const int HttpPort = 5178;

// Ensure only one BeamDeck Desktop instance owns ports 5177/5178
var currentPid = Environment.ProcessId;
foreach (var proc in Process.GetProcessesByName("BeamDeck.Desktop")
             .Concat(Process.GetProcessesByName("PPTControl.Desktop")))
{
    if (proc.Id != currentPid)
    {
        try { proc.Kill(true); proc.WaitForExit(2000); } catch { }
    }
}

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
    options.Listen(IPAddress.Any, HttpsPort, listenOptions =>
    {
        listenOptions.UseHttps(serverCert);
    });
    options.Listen(IPAddress.Any, HttpPort);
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

// Start embedded Kestrel web/WebSocket server and surface any port binding error
try
{
    app.StartAsync(cts.Token).GetAwaiter().GetResult();
}
catch (Exception ex)
{
    MessageBox.Show(
        $"BeamDeck could not start its local server on port {HttpPort}.\n\n{ex.Message}",
        "BeamDeck Desktop",
        MessageBoxButtons.OK,
        MessageBoxIcon.Error);
    return;
}

// Run WinForms System Tray on the main STA thread
ApplicationConfiguration.Initialize();
using var trayContext = new TrayApplicationContext(sessionToken, HttpPort, wsHub, pptBridge);
Application.Run(trayContext);

cts.Cancel();
try { app.StopAsync().GetAwaiter().GetResult(); } catch { }
