using System.Runtime.InteropServices;

namespace BeamDeck.Desktop.Services;

public sealed class PresentationState
{
    public string Type { get; set; } = "state";
    public string MachineName { get; set; } = Environment.MachineName;
    public string App { get; set; } = "powerpoint";
    public string FileName { get; set; } = "Universal Keyboard Mode";
    public bool InSlideshow { get; set; }
    public int CurrentSlide { get; set; } = 1;
    public int TotalSlides { get; set; }
    public string Notes { get; set; } = string.Empty;
    public bool LaserActive { get; set; }
}

public sealed class PowerPointBridge
{
    private readonly string _cacheDir;
    private readonly object _comLock = new();
    private bool _laserActive;
    private bool _keyboardSlideshowActive;
    private string? _lastExportedFile;

    public event Action<bool>? LaserStateChanged;
    public event Action<int>? LaserSizeChanged;

    public PowerPointBridge()
    {
        _cacheDir = Path.Combine(Path.GetTempPath(), "BeamDeck", "slides");
        Directory.CreateDirectory(_cacheDir);
    }

    public string CacheDir => _cacheDir;

    public string? EnsureSlideImage(int index)
    {
        if (index < 1) return null;
        var outPath = Path.Combine(_cacheDir, $"slide_{index}.png");
        if (File.Exists(outPath))
            return outPath;

        lock (_comLock)
        {
            if (File.Exists(outPath))
                return outPath;

            try
            {
                dynamic? ppt = GetActivePowerPoint();
                if (ppt is null) return null;

                dynamic? pres = null;
                if (ppt!.SlideShowWindows.Count > 0)
                    pres = ppt!.SlideShowWindows[1].Presentation;
                else if (ppt!.Presentations.Count > 0)
                    pres = ppt!.ActivePresentation;

                if (pres is not null && index <= (int)pres.Slides.Count)
                {
                    pres.Slides[index].Export(outPath, "PNG", 960, 540);
                    return File.Exists(outPath) ? outPath : null;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PPTControl] Slide {index} export failed: {ex.Message}");
            }
        }

        return null;
    }

    public PresentationState GetState()
    {
        var state = new PresentationState
        {
            MachineName = Environment.MachineName,
            LaserActive = _laserActive
        };

        try
        {
            dynamic? ppt = GetActivePowerPoint();
            if (ppt is null || (int)ppt.Presentations.Count == 0)
            {
                state.App = "keyboard";
                state.FileName = "Universal Keyboard Mode (PDF, Browser, Slides)";
                state.InSlideshow = _keyboardSlideshowActive;
                return state;
            }

            dynamic? pres = null;
            try
            {
                if (ppt.SlideShowWindows.Count > 0)
                {
                    var ssw = ppt.SlideShowWindows[1];
                    pres = ssw.Presentation;
                    state.InSlideshow = true;
                    state.CurrentSlide = (int)ssw.View.CurrentShowPosition;
                }
                else if (ppt.Presentations.Count > 0)
                {
                    pres = ppt.ActivePresentation;
                    state.InSlideshow = false;
                    try
                    {
                        state.CurrentSlide = (int)ppt.ActiveWindow.View.Slide.SlideIndex;
                    }
                    catch
                    {
                        state.CurrentSlide = 1;
                    }
                }
            }
            catch
            {
                // Ignore transient COM busy errors during slide transitions
            }

            if (pres is not null)
            {
                state.FileName = (string)pres.Name;
                state.TotalSlides = (int)pres.Slides.Count;
                state.Notes = ExtractNotes(pres, state.CurrentSlide);

                if (_lastExportedFile != state.FileName)
                {
                    _lastExportedFile = state.FileName;
                    ClearSlideCache();
                }
            }
        }
        catch
        {
            // PowerPoint not running or COM unavailable
        }

        return state;
    }

    public void ExecuteCommand(string action, int? slide = null, int dx = 0, int dy = 0, bool? active = null, int? size = null)
    {
        try
        {
            dynamic? ppt = GetActivePowerPoint();
            switch (action)
            {
                case "start":
                    if (ppt is not null && ppt!.Presentations.Count > 0)
                        ppt!.ActivePresentation.SlideShowSettings.Run();
                    else
                    {
                        _keyboardSlideshowActive = true;
                        SendKey(0x74); // F5
                    }
                    break;

                case "startCurrent":
                    if (ppt is not null && ppt!.Presentations.Count > 0)
                    {
                        var cur = (int)ppt!.ActiveWindow.View.Slide.SlideIndex;
                        var settings = ppt!.ActivePresentation.SlideShowSettings;
                        settings.StartingSlide = cur;
                        settings.EndingSlide = ppt!.ActivePresentation.Slides.Count;
                        settings.Run();
                    }
                    else
                    {
                        _keyboardSlideshowActive = true;
                    }
                    break;

                case "end":
                    if (ppt is not null && ppt!.SlideShowWindows.Count > 0)
                        ppt!.SlideShowWindows[1].View.Exit();
                    else
                    {
                        _keyboardSlideshowActive = false;
                        SendKey(0x1B); // Esc
                    }
                    _laserActive = false;
                    LaserStateChanged?.Invoke(false);
                    break;

                case "next":
                    if (ppt is not null && ppt!.SlideShowWindows.Count > 0)
                        ppt!.SlideShowWindows[1].View.Next();
                    else
                        SendKey(0x27); // Right Arrow
                    break;

                case "prev":
                    if (ppt is not null && ppt!.SlideShowWindows.Count > 0)
                        ppt!.SlideShowWindows[1].View.Previous();
                    else
                        SendKey(0x25); // Left Arrow
                    break;

                case "first":
                    if (ppt is not null && ppt!.SlideShowWindows.Count > 0)
                        ppt!.SlideShowWindows[1].View.First();
                    else
                        SendKey(0x24); // Home
                    break;

                case "goto":
                    if (slide.GetValueOrDefault() > 0 && ppt is not null && ppt!.SlideShowWindows.Count > 0)
                        ppt!.SlideShowWindows[1].View.GotoSlide(slide.GetValueOrDefault());
                    break;

                case "blackScreen":
                    SendKey(0x42); // 'B' key in PowerPoint slideshow
                    break;

                case "laserToggle":
                    _laserActive = active ?? !_laserActive;
                    LaserStateChanged?.Invoke(_laserActive);
                    if (ppt is not null && ppt!.SlideShowWindows.Count > 0)
                    {
                        try
                        {
                            // 3 = ppSlideShowPointerAlwaysHidden (hides white arrow so only red laser dot shows)
                            // 1 = ppSlideShowPointerArrow (restores normal arrow)
                            ppt!.SlideShowWindows[1].View.PointerType = _laserActive ? 3 : 1;
                        }
                        catch { }
                    }
                    break;

                case "laserMove":
                    if (GetCursorPos(out var pt))
                        SetCursorPos(pt.X + dx, pt.Y + dy);
                    break;

                case "laserSize":
                    if (size.HasValue)
                        LaserSizeChanged?.Invoke(size.Value);
                    break;

                case "leftClick":
                    mouse_event(0x0002, 0, 0, 0, UIntPtr.Zero);
                    mouse_event(0x0004, 0, 0, 0, UIntPtr.Zero);
                    break;

                case "rightClick":
                    mouse_event(0x0008, 0, 0, 0, UIntPtr.Zero);
                    mouse_event(0x0010, 0, 0, 0, UIntPtr.Zero);
                    break;
            }
        }
        catch
        {
            // Fallback to keyboard navigation if COM is busy
            if (action == "next") SendKey(0x27);
            else if (action == "prev") SendKey(0x25);
        }
    }

    private static string ExtractNotes(dynamic pres, int slideIndex)
    {
        try
        {
            if (slideIndex < 1 || slideIndex > (int)pres.Slides.Count)
                return string.Empty;

            var slide = pres.Slides[slideIndex];
            var notesPage = slide.NotesPage;
            foreach (dynamic shape in notesPage.Shapes)
            {
                // Placeholder type 2 = ppPlaceholderBody (speaker notes text)
                if ((int)shape.Type == 14 && (int)shape.PlaceholderFormat.Type == 2)
                {
                    if ((int)shape.HasTextFrame != 0 && (int)shape.TextFrame.HasText != 0)
                        return (string)shape.TextFrame.TextRange.Text;
                }
            }
        }
        catch
        {
            // Notes unavailable
        }

        return string.Empty;
    }

    private void ClearSlideCache()
    {
        try
        {
            foreach (var file in Directory.GetFiles(_cacheDir, "slide_*.png"))
                File.Delete(file);
        }
        catch
        {
            // Ignore cleanup errors
        }
    }

    private static dynamic? GetActivePowerPoint()
    {
        try
        {
            return Marshal2.GetActiveObject("PowerPoint.Application");
        }
        catch
        {
            return null;
        }
    }

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int X, int Y);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    private static void SendKey(byte vk)
    {
        keybd_event(vk, 0, 0, UIntPtr.Zero);
        keybd_event(vk, 0, 2, UIntPtr.Zero);
    }

    private static void SendCtrlKey(byte vk)
    {
        const byte vkControl = 0x11;
        keybd_event(vkControl, 0, 0, UIntPtr.Zero);
        keybd_event(vk, 0, 0, UIntPtr.Zero);
        keybd_event(vk, 0, 2, UIntPtr.Zero);
        keybd_event(vkControl, 0, 2, UIntPtr.Zero);
    }
}

internal static class Marshal2
{
    [DllImport("oleaut32.dll", PreserveSig = false)]
    private static extern void GetActiveObject(ref Guid rclsid, IntPtr pvReserved, [MarshalAs(UnmanagedType.IUnknown)] out object ppunk);

    [DllImport("ole32.dll")]
    private static extern int CLSIDFromProgID([MarshalAs(UnmanagedType.LPWStr)] string lpszProgID, out Guid pclsid);

    public static object? GetActiveObject(string progId)
    {
        var hr = CLSIDFromProgID(progId, out var clsid);
        if (hr != 0) return null;
        GetActiveObject(ref clsid, IntPtr.Zero, out var obj);
        return obj;
    }
}
