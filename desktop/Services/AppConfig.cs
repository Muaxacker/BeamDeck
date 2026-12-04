using System.Reflection;

namespace BeamDeck.Desktop.Services;

public static class AppConfig
{
    public const int HttpsPort = 5177;
    public const int HttpPort = 5178;
    public const string WsPath = "/ws";
    public const string HealthPath = "/api/health";
    public const string SlidesPathPrefix = "/api/slides";

    public const int MaxWebSocketMessageBytes = 16 * 1024;
    public const int MaxConnectedClients = 8;
    public const int MaxCommandsPerSecond = 60;
    public static readonly TimeSpan LaserInactivityTimeout = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan StatePollInterval = TimeSpan.FromMilliseconds(400);
    public static readonly TimeSpan PeriodicBroadcastInterval = TimeSpan.FromSeconds(5);

    public static string AppVersion
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            return v is null ? "1.0.5" : $"{v.Major}.{v.Minor}.{Math.Max(0, v.Build)}";
        }
    }
}
