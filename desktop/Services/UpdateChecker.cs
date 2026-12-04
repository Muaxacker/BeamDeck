using System.Diagnostics;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Forms;

namespace BeamDeck.Desktop.Services;

public static class UpdateChecker
{
    private const string LatestReleaseApi = "https://api.github.com/repos/Muaxacker/BeamDeck/releases/latest";

    public static async Task CheckForUpdatesAsync(bool silentIfUpToDate)
    {
        try
        {
            if (!SemanticVersion.TryParse(AppConfig.AppVersion, out var current))
                current = new SemanticVersion(1, 0, 5);

            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("BeamDeck", current.ToString()));

            var json = await http.GetStringAsync(LatestReleaseApi);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var tag = root.GetProperty("tag_name").GetString();
            if (!SemanticVersion.TryParse(tag, out var latest))
                return;

            if (latest <= current)
            {
                if (!silentIfUpToDate)
                {
                    MessageBox.Show(
                        $"You are on the latest version (v{current}).",
                        "BeamDeck Updates",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                return;
            }

            string? installerUrl = null;
            string? checksumsUrl = null;
            if (root.TryGetProperty("assets", out var assets))
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    var name = asset.GetProperty("name").GetString();
                    if (string.Equals(name, "BeamDeck-Setup.exe", StringComparison.OrdinalIgnoreCase))
                        installerUrl = asset.GetProperty("browser_download_url").GetString();
                    else if (string.Equals(name, "SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase))
                        checksumsUrl = asset.GetProperty("browser_download_url").GetString();
                }
            }

            if (string.IsNullOrEmpty(installerUrl))
                return;

            var confirm = MessageBox.Show(
                $"BeamDeck v{latest} is available (you have v{current}).\n\nDownload, verify SHA-256, and install the update in place now?",
                "BeamDeck Update Available",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information);

            if (confirm != DialogResult.Yes)
                return;

            string? expectedHash = null;
            if (!string.IsNullOrEmpty(checksumsUrl))
            {
                var sumsText = await http.GetStringAsync(checksumsUrl);
                expectedHash = ParseExpectedHash(sumsText, "BeamDeck-Setup.exe");
            }

            var tempInstaller = Path.Combine(Path.GetTempPath(), $"BeamDeck-Setup-{latest}.exe");
            await using (var stream = await http.GetStreamAsync(installerUrl))
            await using (var fs = File.Create(tempInstaller))
            {
                await stream.CopyToAsync(fs);
            }

            if (!string.IsNullOrEmpty(expectedHash))
            {
                var actualHash = await ComputeSha256Async(tempInstaller);
                if (!string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(tempInstaller); } catch { }
                    AppLogger.Error("Update", $"SHA-256 mismatch for BeamDeck-Setup.exe. Expected {expectedHash}, got {actualHash}.");
                    MessageBox.Show(
                        "Update download failed SHA-256 integrity verification and was deleted.",
                        "BeamDeck Security",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }
            }
            else
            {
                AppLogger.Warn("Update", "SHA256SUMS.txt not found on release; user prompted before running unsigned installer.");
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
            AppLogger.Error("Update", "Update check/install failed.", ex);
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

    public static string? ParseExpectedHash(string checksumsText, string fileName)
    {
        foreach (var rawLine in checksumsText.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            var parts = line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                var hash = parts[0].Trim();
                var name = parts[^1].Trim().TrimStart('*');
                if (name.EndsWith(fileName, StringComparison.OrdinalIgnoreCase) && hash.Length == 64)
                    return hash;
            }
        }
        return null;
    }

    private static async Task<string> ComputeSha256Async(string filePath)
    {
        await using var stream = File.OpenRead(filePath);
        var bytes = await SHA256.HashDataAsync(stream);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
