using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using BeamDeck.Desktop.Services;
using QRCoder;

namespace BeamDeck.Desktop.UI;

public sealed class QrPairingForm : Form
{
    private readonly PairingService _pairing;
    private readonly int _port;
    private readonly PictureBox _qrBox;
    private readonly ComboBox _ipCombo;
    private readonly Label _urlLabel;

    public QrPairingForm(PairingService pairing, int port)
    {
        _pairing = pairing;
        _port = port;
        _pairing.TokenRotated += _ =>
        {
            if (IsDisposed) return;
            if (InvokeRequired) BeginInvoke(RefreshQr);
            else RefreshQr();
        };

        Text = "BeamDeck — Pair Device";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(24, 12, 12);
        ForeColor = Color.WhiteSmoke;
        ClientSize = new Size(380, 616);

        var qrContainer = new Panel
        {
            BackColor = Color.White,
            Size = new Size(300, 300),
            Location = new Point(40, 24)
        };

        _qrBox = new PictureBox
        {
            SizeMode = PictureBoxSizeMode.Zoom,
            Dock = DockStyle.Fill,
            Padding = new Padding(12)
        };
        qrContainer.Controls.Add(_qrBox);

        var hintLabel = new Label
        {
            Text = "Scan this code with your phone or tablet to\nconnect over Wi-Fi or a hotspot.",
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.FromArgb(215, 215, 215),
            Font = new Font("Segoe UI", 9.5f),
            Location = new Point(24, 336),
            Size = new Size(332, 42)
        };

        var card = new Panel
        {
            BackColor = Color.FromArgb(42, 42, 42),
            Location = new Point(24, 388),
            Size = new Size(332, 136)
        };

        var netTitle = new Label
        {
            Text = "Network address",
            ForeColor = Color.FromArgb(200, 200, 200),
            Font = new Font("Segoe UI", 8.5f),
            Location = new Point(12, 10),
            AutoSize = true
        };

        _ipCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.FromArgb(58, 58, 58),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f),
            Location = new Point(12, 32),
            Size = new Size(308, 28)
        };

        _urlLabel = new Label
        {
            ForeColor = Color.FromArgb(165, 165, 165),
            Font = new Font("Segoe UI", 8f),
            Location = new Point(12, 68),
            Size = new Size(308, 60),
            Text = "Both devices must be on the same network: Wi-Fi,\nEthernet, or connect this PC to your phone's hotspot."
        };

        card.Controls.Add(netTitle);
        card.Controls.Add(_ipCombo);
        card.Controls.Add(_urlLabel);

        var firewallBtn = new Button
        {
            Text = "Allow Firewall",
            BackColor = Color.FromArgb(48, 26, 26),
            ForeColor = Color.WhiteSmoke,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8.5f),
            Location = new Point(24, 546),
            Size = new Size(136, 36),
            Cursor = Cursors.Hand
        };
        firewallBtn.FlatAppearance.BorderColor = Color.FromArgb(90, 45, 45);
        firewallBtn.Click += (_, _) => AllowFirewallRule(_port);

        var doneBtn = new Button
        {
            Text = "Done",
            BackColor = Color.FromArgb(255, 87, 51),
            ForeColor = Color.FromArgb(18, 7, 7),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 9.5f),
            Location = new Point(220, 546),
            Size = new Size(136, 36),
            Cursor = Cursors.Hand
        };
        doneBtn.FlatAppearance.BorderSize = 0;
        doneBtn.Click += (_, _) => Close();

        Controls.Add(qrContainer);
        Controls.Add(hintLabel);
        Controls.Add(card);
        Controls.Add(firewallBtn);
        Controls.Add(doneBtn);

        var ips = NetworkHelper.GetLocalIPv4Addresses();
        foreach (var ip in ips)
            _ipCombo.Items.Add(ip);

        _ipCombo.SelectedIndexChanged += (_, _) => RefreshQr();
        if (_ipCombo.Items.Count > 0)
            _ipCombo.SelectedIndex = 0;
    }

    private void RefreshQr()
    {
        if (_ipCombo.SelectedItem is not string ip)
            return;

        var url = $"http://{ip}:{_port}/?token={_pairing.CurrentToken}";
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
        using var qrCode = new QRCode(data);
        var bmp = qrCode.GetGraphic(10);

        _qrBox.Image?.Dispose();
        _qrBox.Image = bmp;
    }

    public static void AllowFirewallRule(int port)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "netsh",
                Arguments = $"advfirewall firewall add rule name=\"BeamDeck Desktop\" dir=in action=allow protocol=TCP localport={port} profile=private",
                Verb = "runas",
                UseShellExecute = true,
                CreateNoWindow = true
            };
            Process.Start(psi)?.WaitForExit(5000);
            MessageBox.Show($"Windows Firewall rule added for TCP port {port}.", "BeamDeck", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch
        {
            MessageBox.Show("Could not add firewall rule (admin permission cancelled).", "BeamDeck", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
