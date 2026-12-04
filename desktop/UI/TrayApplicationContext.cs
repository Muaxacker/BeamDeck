using System.Drawing;
using System.Windows.Forms;
using BeamDeck.Desktop.Services;
using Microsoft.Win32;

namespace BeamDeck.Desktop.UI;

public sealed class TrayApplicationContext : ApplicationContext
{
    private const string StartupRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupAppName = "BeamDeck";

    private readonly NotifyIcon _trayIcon;
    private readonly PairingService _pairing;
    private readonly int _port;
    private readonly WebSocketHub _hub;
    private readonly ToolStripMenuItem _startupItem;
    private readonly LaserOverlayForm _laserOverlay;
    private QrPairingForm? _qrForm;

    public TrayApplicationContext(PairingService pairing, int port, WebSocketHub hub, PowerPointBridge pptBridge)
    {
        _pairing = pairing;
        _port = port;
        _hub = hub;

        _laserOverlay = new LaserOverlayForm();
        pptBridge.LaserStateChanged += active => _laserOverlay.SetLaserActive(active);
        pptBridge.LaserSizeChanged += size => _laserOverlay.SetLaserSize(size);

        var menu = new ContextMenuStrip
        {
            Renderer = new DarkMenuRenderer(),
            BackColor = Color.FromArgb(28, 16, 16),
            ForeColor = Color.WhiteSmoke
        };

        var headerItem = new ToolStripMenuItem("BeamDeck Desktop") { Enabled = false };
        var qrItem = new ToolStripMenuItem("Show pairing QR code", null, (_, _) => ShowQrDialog());
        var rotateItem = new ToolStripMenuItem("Rotate token & disconnect all", null, (_, _) =>
        {
            _pairing.RotateToken();
            _ = _hub.DisconnectAllAsync();
            ShowQrDialog();
        });
        var firewallItem = new ToolStripMenuItem($"Allow Private Firewall (Port {_port})", null, (_, _) => QrPairingForm.AllowFirewallRule(_port));
        _startupItem = new ToolStripMenuItem("Start with Windows", null, (_, _) => ToggleStartup())
        {
            Checked = IsStartupEnabled()
        };
        var devicesItem = new ToolStripMenuItem("Connected devices", null, (_, _) =>
        {
            MessageBox.Show(
                $"Connected clients: {_hub.ConnectedCount}\nHTTP Port: {_port}\nVersion: v{AppConfig.AppVersion}",
                "BeamDeck Desktop",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        });
        var updateItem = new ToolStripMenuItem("Check for updates", null, (_, _) =>
            _ = UpdateChecker.CheckForUpdatesAsync(silentIfUpToDate: false));
        var exitItem = new ToolStripMenuItem("Exit", null, (_, _) => ExitApplication());

        menu.Items.Add(headerItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(qrItem);
        menu.Items.Add(rotateItem);
        menu.Items.Add(firewallItem);
        menu.Items.Add(_startupItem);
        menu.Items.Add(devicesItem);
        menu.Items.Add(updateItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        _trayIcon = new NotifyIcon
        {
            Icon = LoadAppIcon(),
            Text = "BeamDeck Desktop",
            ContextMenuStrip = menu,
            Visible = true
        };

        _trayIcon.DoubleClick += (_, _) => ShowQrDialog();

        // Auto-open QR pairing dialog on launch for zero-friction setup
        ShowQrDialog();

        // Silently check GitHub Releases for newer versions in background
        _ = Task.Run(async () =>
        {
            await Task.Delay(4000);
            await UpdateChecker.CheckForUpdatesAsync(silentIfUpToDate: true);
        });
    }

    private static Icon LoadAppIcon()
    {
        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "beamdeck.ico");
            if (File.Exists(iconPath))
                return new Icon(iconPath);
        }
        catch { }
        return SystemIcons.Application;
    }

    private static bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(StartupRegKey, false);
        return key?.GetValue(StartupAppName) is not null;
    }

    private void ToggleStartup()
    {
        using var key = Registry.CurrentUser.OpenSubKey(StartupRegKey, true);
        if (key is null) return;

        if (IsStartupEnabled())
        {
            key.DeleteValue(StartupAppName, false);
            _startupItem.Checked = false;
        }
        else
        {
            var exePath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exePath))
            {
                key.SetValue(StartupAppName, $"\"{exePath}\"");
                _startupItem.Checked = true;
            }
        }
    }

    public void ShowQrDialog()
    {
        if (_qrForm is { IsDisposed: false })
        {
            if (_qrForm.InvokeRequired)
            {
                _qrForm.BeginInvoke(() => { _qrForm.Show(); _qrForm.BringToFront(); });
            }
            else
            {
                _qrForm.Show();
                _qrForm.BringToFront();
            }
            return;
        }

        _qrForm = new QrPairingForm(_pairing, _port);
        _qrForm.Show();
    }

    private void ExitApplication()
    {
        _laserOverlay.SetLaserActive(false);
        _laserOverlay.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        Application.Exit();
    }

    private sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable()) { }
    }

    private sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuItemSelected => Color.FromArgb(68, 26, 22);
        public override Color MenuItemBorder => Color.FromArgb(120, 45, 38);
        public override Color MenuBorder => Color.FromArgb(55, 35, 35);
        public override Color ToolStripDropDownBackground => Color.FromArgb(28, 16, 16);
        public override Color ImageMarginGradientBegin => Color.FromArgb(28, 16, 16);
        public override Color ImageMarginGradientMiddle => Color.FromArgb(28, 16, 16);
        public override Color ImageMarginGradientEnd => Color.FromArgb(28, 16, 16);
    }
}
