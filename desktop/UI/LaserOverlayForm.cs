using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BeamDeck.Desktop.UI;

public sealed class LaserOverlayForm : Form
{
    private readonly System.Windows.Forms.Timer _followTimer;
    private int _dotSize = 36;

    public LaserOverlayForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(_dotSize, _dotSize);

        // Force Win32 handle creation on the UI thread so InvokeRequired works from background threads
        _ = Handle;

        _followTimer = new System.Windows.Forms.Timer { Interval = 16 };
        _followTimer.Tick += (_, _) => UpdatePosition();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            // WS_EX_LAYERED (0x80000) | WS_EX_TRANSPARENT (0x20) | WS_EX_TOOLWINDOW (0x80) | WS_EX_NOACTIVATE (0x08000000)
            cp.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000;
            return cp;
        }
    }

    protected override bool ShowWithoutActivation => true;

    public void SetLaserActive(bool active)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => SetLaserActive(active));
            return;
        }

        if (active)
        {
            UpdatePosition();
            Show();
            RenderLaserBitmap();
            _followTimer.Start();
        }
        else
        {
            _followTimer.Stop();
            Hide();
        }
    }

    public void SetLaserSize(int size)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => SetLaserSize(size));
            return;
        }

        _dotSize = Math.Clamp(size, 16, 96);
        Size = new Size(_dotSize, _dotSize);
        UpdatePosition();
        if (Visible)
            RenderLaserBitmap();
    }

    private void UpdatePosition()
    {
        var pos = Cursor.Position;
        var x = pos.X - _dotSize / 2;
        var y = pos.Y - _dotSize / 2;
        SetWindowPos(Handle, new IntPtr(-1), x, y, _dotSize, _dotSize, 0x0010 | 0x0001); // SWP_NOACTIVATE | SWP_NOSIZE
    }

    private void RenderLaserBitmap()
    {
        using var bmp = new Bitmap(_dotSize, _dotSize, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var path = new GraphicsPath();
            path.AddEllipse(0, 0, _dotSize - 1, _dotSize - 1);
            using var pgb = new PathGradientBrush(path)
            {
                CenterColor = Color.FromArgb(255, 255, 50, 35),
                SurroundColors = [Color.FromArgb(0, 255, 20, 15)]
            };
            g.FillEllipse(pgb, 0, 0, _dotSize - 1, _dotSize - 1);

            float core = Math.Max(4f, _dotSize * 0.22f);
            using var coreBrush = new SolidBrush(Color.FromArgb(250, 255, 225, 220));
            g.FillEllipse(coreBrush, (_dotSize - core) / 2f, (_dotSize - core) / 2f, core, core);
        }

        SetBitmap(bmp);
    }

    private void SetBitmap(Bitmap bitmap)
    {
        IntPtr screenDc = GetDC(IntPtr.Zero);
        IntPtr memDc = CreateCompatibleDC(screenDc);
        IntPtr hBitmap = IntPtr.Zero;
        IntPtr oldBitmap = IntPtr.Zero;

        try
        {
            hBitmap = bitmap.GetHbitmap(Color.FromArgb(0));
            oldBitmap = SelectObject(memDc, hBitmap);

            var size = new SIZE(bitmap.Width, bitmap.Height);
            var pointSource = new POINT(0, 0);
            var pos = Cursor.Position;
            var topPos = new POINT(pos.X - _dotSize / 2, pos.Y - _dotSize / 2);
            var blend = new BLENDFUNCTION
            {
                BlendOp = 0, // AC_SRC_OVER
                BlendFlags = 0,
                SourceConstantAlpha = 255,
                AlphaFormat = 1 // AC_SRC_ALPHA
            };

            UpdateLayeredWindow(Handle, screenDc, ref topPos, ref size, memDc, ref pointSource, 0, ref blend, 2);
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, screenDc);
            if (hBitmap != IntPtr.Zero)
            {
                SelectObject(memDc, oldBitmap);
                DeleteObject(hBitmap);
            }
            DeleteDC(memDc);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _followTimer.Dispose();
        base.Dispose(disposing);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT(int x, int y) { public int X = x; public int Y = y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE(int cx, int cy) { public int CX = cx; public int CY = cy; }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct BLENDFUNCTION
    {
        public byte BlendOp;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
        IntPtr hdcSrc, ref POINT pprSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

    [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern IntPtr CreateCompatibleDC(IntPtr hDC);

    [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern bool DeleteDC(IntPtr hdc);

    [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

    [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern bool DeleteObject(IntPtr hObject);
}
