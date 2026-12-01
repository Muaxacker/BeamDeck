using System.Diagnostics;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using System.Windows.Forms;

namespace BeamDeck.Desktop.Services;

public static class UpdateChecker
{
    private const string LatestReleaseApi = "https://api.github.com/repos/Muaxacker/BeamDeck/releases/latest";

    public static Version CurrentVersion =>
        Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0);

    public static async Task CheckForUpdatesAsync(bool silentIfUpToDate)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("BeamDeck", CurrentVersion.ToString(3)));

            var json = await http.GetStringAsync(LatestReleaseApi);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var tag = root.GetProperty("tag_name").GetString()?.TrimStart('v', 'V') ?? "";
            if (!Version.TryParse(tag, out var latestVersion))
                return;

            var current3 = new Version(CurrentVersion.Major, CurrentVersion.Minor, Math.Max(0, CurrentVersion.Build));
            if (latestVersion <= current3)
            {
                if (!silentIfUpToDate)
                {
                    MessageBox.Show(
                        $"You are on the latest version (v{current3}).",
                        "BeamDeck Updates",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                return;
            }

            string? installerUrl = null;
            if (root.TryGetProperty("assets", out var assets))
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    var name = asset.GetProperty("name").GetString();
                    if (string.Equals(name, "BeamDeck-Setup.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        installerUrl = asset.GetProperty("browser_download_url").GetString();
                        break;
                    }
                }
            }

            if (string.IsNullOrEmpty(installerUrl))
                return;

            var confirm = MessageBox.Show(
                $"BeamDeck v{latestVersion} is available (you have v{current3}).\n\nDownload and install the update in place now?",
                "BeamDeck Update Available",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information);

            if (confirm != DialogResult.Yes)
                return;

            var tempInstaller = Path.Combine(Path.GetTempPath(), "BeamDeck-Setup.exe");
            await using (var stream = await http.GetStreamAsync(installerUrl))
            await using (var fs = File.Create(tempInstaller))
            {
                await stream.CopyToAsync(fs);
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = tempInstaller,
                Arguments = "/SILENT /CLOSEAPPLICATIONS",
                UseShellExecute = true
            });

            Application.Exit();
        }
        catch (Exception ex)
        {
            if (!silentIfUpToDate)
            {
                MessageBox.Show(
                    $"Could not check for updates.\n\n{ex.Message}",
                    "BeamDeck Updates",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }
    }
}
