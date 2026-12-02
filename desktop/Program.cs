using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Windows.Forms;
using BeamDeck.Desktop.Services;
using BeamDeck.Desktop.UI;

if (args.Length >= 2 && args[0] == "--capture-qr")
{
    ApplicationConfiguration.Initialize();
    var demoPairing = new PairingService("beamdeck-demo-token");
    using var form = new QrPairingForm(demoPairing, AppConfig.HttpPort);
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

const string SingleInstanceMutexName = "Local\\BeamDeck.Desktop.SingleInstance";
const string BringToFrontEventName = "Local\\BeamDeck.Desktop.BringToFront";

using var singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out bool isFirstInstance);
if (!isFirstInstance)
{
    try
    {
        using var ev = EventWaitHandle.OpenExisting(BringToFrontEventName);
        ev.Set();
    }
    catch
    {
        MessageBox.Show("BeamDeck Desktop is already running in the system tray.", "BeamDeck Desktop",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
    return;
}

using var bringToFrontEvent = new EventWaitHandle(false, EventResetMode.AutoReset, BringToFrontEventName);
var pairingService = new PairingService();

static X509Certificate2 CreateSelfSignedCert()
{
    using var rsa = RSA.Create(2048);
    var req = new CertificateRequest("CN=BeamDeck", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(5));
    return X509CertificateLoader.LoadPkcs12(cert.Export(X509ContentType.Pfx), (string?)null);
}

using var pptBridge = new PowerPointBridge();
var wsHub = new WebSocketHub(pptBridge);

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();

var serverCert = CreateSelfSignedCert();
builder.WebHost.ConfigureKestrel(options =>
{
    options.Listen(IPAddress.Any, AppConfig.HttpsPort, listenOptions =>
    {
        listenOptions.UseHttps(serverCert);
    });
    options.Listen(IPAddress.Any, AppConfig.HttpPort);
});

var app = builder.Build();
app.UseWebSockets();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet(AppConfig.HealthPath, () => Results.Ok(new
{
    status = "ok",
    machine = Environment.MachineName,
    version = AppConfig.AppVersion,
    connectedClients = wsHub.ConnectedCount
}));

app.MapGet($"{AppConfig.SlidesPathPrefix}/{{index:int}}.png", async (int index, HttpContext ctx) =>
{
    var token = ctx.Request.Query["token"].ToString();
    if (!pairingService.ValidateToken(token))
    {
        AppLogger.Warn("Auth", $"Unauthorized slide image request from {ctx.Connection.RemoteIpAddress}.");
        return Results.Unauthorized();
    }

    var path = await pptBridge.EnsureSlideImageAsync(index, ctx.RequestAborted);
    if (path is null || !File.Exists(path))
        return Results.NotFound();

    return Results.File(path, "image/png");
});

app.Map(AppConfig.WsPath, async (HttpContext ctx) =>
{
    if (!ctx.WebSockets.IsWebSocketRequest)
    {
        ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    var token = ctx.Request.Query["token"].ToString();
    if (!pairingService.ValidateToken(token))
    {
        AppLogger.Warn("Auth", $"Rejected WebSocket pairing attempt from {ctx.Connection.RemoteIpAddress}.");
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }

    using var socket = await ctx.WebSockets.AcceptWebSocketAsync();
    await wsHub.HandleClientAsync(socket, ctx.RequestAborted);
});

using var cts = new CancellationTokenSource();

// Background state sync loop (broadcasts only on meaningful changes or periodic fallback)
_ = Task.Run(async () =>
{
    while (!cts.Token.IsCancellationRequested)
    {
        if (wsHub.ConnectedCount > 0)
            await wsHub.BroadcastStateAsync(force: false, cts.Token);

        await Task.Delay(AppConfig.StatePollInterval, cts.Token);
    }
}, cts.Token);

try
{
    app.StartAsync(cts.Token).GetAwaiter().GetResult();
    AppLogger.Info("Server", $"BeamDeck v{AppConfig.AppVersion} listening on HTTP {AppConfig.HttpPort} and HTTPS {AppConfig.HttpsPort}.");
}
catch (Exception ex)
{
    AppLogger.Error("Server", $"Failed to bind HTTP {AppConfig.HttpPort} / HTTPS {AppConfig.HttpsPort}.", ex);
    MessageBox.Show(
        $"BeamDeck could not start its local server on port {AppConfig.HttpPort}.\n\n{ex.Message}",
        "BeamDeck Desktop",
        MessageBoxButtons.OK,
        MessageBoxIcon.Error);
    return;
}

ApplicationConfiguration.Initialize();
using var trayContext = new TrayApplicationContext(pairingService, AppConfig.HttpPort, wsHub, pptBridge);

// Listen for second-instance activation signal to bring QR window forward
var uiSync = SynchronizationContext.Current;
_ = Task.Run(() =>
{
    while (!cts.Token.IsCancellationRequested)
    {
        if (bringToFrontEvent.WaitOne(500))
            uiSync?.Post(_ => trayContext.ShowQrDialog(), null);
    }
}, cts.Token);

Application.Run(trayContext);

AppLogger.Info("Server", "BeamDeck Desktop shutting down.");
cts.Cancel();
try { await wsHub.DisconnectAllAsync(); } catch { }
try { app.StopAsync().GetAwaiter().GetResult(); } catch { }
