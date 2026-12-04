using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace BeamDeck.Desktop.Services;

public sealed record PresentationState
{
    public string Type { get; init; } = "state";
    public string MachineName { get; init; } = Environment.MachineName;
    public string App { get; init; } = "powerpoint";
    public string FileName { get; init; } = "Universal Keyboard Mode";
    public bool InSlideshow { get; init; }
    public int CurrentSlide { get; init; } = 1;
    public int TotalSlides { get; init; }
    public string Notes { get; init; } = string.Empty;
    public bool LaserActive { get; init; }
}

public sealed class PowerPointBridge : IPresentationController, IDisposable
{
    private readonly string _cacheRoot;
    private readonly StaDispatcher _sta = new();
    private readonly object _laserLock = new();

    private bool _laserActive;
    private string? _laserControllerClientId;
    private DateTimeOffset _lastLaserActivity = DateTimeOffset.MinValue;
    private bool _keyboardSlideshowActive;
    private string? _activeCacheKey;
    private string? _activeCacheDir;

    public event Action<bool>? LaserStateChanged;
    public event Action<int>? LaserSizeChanged;

    public PowerPointBridge()
    {
        _cacheRoot = Path.Combine(Path.GetTempPath(), "BeamDeck", "slides");
        Directory.CreateDirectory(_cacheRoot);
    }

    public Task<string?> EnsureSlideImageAsync(int index, CancellationToken ct = default)
    {
        if (index < 1 || index > 10000)
            return Task.FromResult<string?>(null);

        return _sta.InvokeAsync(() => EnsureSlideImageOnSta(index), ct);
    }

    public Task<PresentationState> GetStateAsync(CancellationToken ct = default) =>
        _sta.InvokeAsync(GetStateOnSta, ct);

    public Task<CommandResult> ExecuteCommandAsync(string clientId, CommandRequest request, CancellationToken ct = default) =>
        _sta.InvokeAsync(() => ExecuteCommandOnSta(clientId, request), ct);

    public void OnClientDisconnected(string clientId)
    {
        bool shouldReset = false;
        lock (_laserLock)
        {
            if (_laserActive && _laserControllerClientId == clientId)
            {
                _laserActive = false;
                _laserControllerClientId = null;
                shouldReset = true;
            }
        }

        if (shouldReset)
        {
            AppLogger.Info("Laser", $"Controlling client {clientId} disconnected; disabling laser pointer.");
            LaserStateChanged?.Invoke(false);
            _ = _sta.InvokeAsync(RestorePowerPointPointerOnSta);
        }
    }

    public void CheckLaserInactivity()
    {
        bool timedOut = false;
        lock (_laserLock)
        {
            if (_laserActive && DateTimeOffset.UtcNow - _lastLaserActivity > AppConfig.LaserInactivityTimeout)
            {
                _laserActive = false;
                _laserControllerClientId = null;
                timedOut = true;
            }
        }

        if (timedOut)
        {
            AppLogger.Info("Laser", "Laser pointer disabled after inactivity timeout.");
            LaserStateChanged?.Invoke(false);
            _ = _sta.InvokeAsync(RestorePowerPointPointerOnSta);
        }
    }

    private string? EnsureSlideImageOnSta(int index)
    {
        dynamic? ppt = null;
        dynamic? pres = null;
        try
        {
            ppt = GetActivePowerPoint();
            if (ppt is null) return null;

            if (ppt.SlideShowWindows.Count > 0)
                pres = ppt.SlideShowWindows[1].Presentation;
            else if (ppt.Presentations.Count > 0)
                pres = ppt.ActivePresentation;

            if (pres is null) return null;

            var cacheDir = EnsurePresentationCacheDir(pres);
            var outPath = Path.Combine(cacheDir, $"slide_{index}.png");
            if (File.Exists(outPath))
                return outPath;

            int count = (int)pres.Slides.Count;
            if (index <= count)
            {
                dynamic slide = pres.Slides[index];
                try
                {
                    slide.Export(outPath, "PNG", 960, 540);
                }
                finally
                {
                    ReleaseCom(slide);
                }
                return File.Exists(outPath) ? outPath : null;
            }
        }
        catch (COMException ex)
        {
            AppLogger.Warn("PowerPoint", $"Slide {index} COM export error (0x{ex.HResult:X8}): {ex.Message}");
        }
        catch (Exception ex)
        {
            AppLogger.Error("PowerPoint", $"Slide {index} export failed.", ex);
        }
        finally
        {
            ReleaseCom(pres);
            ReleaseCom(ppt);
        }

        return null;
    }

    private PresentationState GetStateOnSta()
    {
        bool laserActive;
        lock (_laserLock) laserActive = _laserActive;

        dynamic? ppt = null;
        dynamic? pres = null;
        try
        {
            ppt = GetActivePowerPoint();
            if (ppt is null || (int)ppt.Presentations.Count == 0)
            {
                return new PresentationState
                {
                    MachineName = Environment.MachineName,
                    App = "keyboard",
                    FileName = "Universal Keyboard Mode (PDF, Browser, Slides)",
                    InSlideshow = _keyboardSlideshowActive,
                    LaserActive = laserActive
                };
            }

            bool inSlideshow = false;
            int currentSlide = 1;
            try
            {
                if (ppt.SlideShowWindows.Count > 0)
                {
                    dynamic ssw = ppt.SlideShowWindows[1];
                    try
                    {
                        pres = ssw.Presentation;
                        inSlideshow = true;
                        currentSlide = (int)ssw.View.CurrentShowPosition;
                    }
                    finally
                    {
                        ReleaseCom(ssw);
                    }
                }
                else if (ppt.Presentations.Count > 0)
                {
                    pres = ppt.ActivePresentation;
                    inSlideshow = false;
                    try
                    {
                        currentSlide = (int)ppt.ActiveWindow.View.Slide.SlideIndex;
                    }
                    catch
                    {
                        currentSlide = 1;
                    }
                }
            }
            catch (COMException)
            {
                // Transient COM busy error during slide transitions
            }

            if (!inSlideshow && laserActive)
            {
                DisableLaserInternal();
                laserActive = false;
            }

            if (pres is not null)
            {
                var name = (string)pres.Name;
                var total = (int)pres.Slides.Count;
                var notes = ExtractNotes(pres, currentSlide);
                EnsurePresentationCacheDir(pres);

                return new PresentationState
                {
                    MachineName = Environment.MachineName,
                    App = "powerpoint",
                    FileName = name,
                    InSlideshow = inSlideshow,
                    CurrentSlide = currentSlide,
                    TotalSlides = total,
                    Notes = notes,
                    LaserActive = laserActive
                };
            }
        }
        catch (COMException ex)
        {
            AppLogger.Warn("PowerPoint", $"COM state read error (0x{ex.HResult:X8}).");
        }
        catch (Exception ex)
        {
            AppLogger.Error("PowerPoint", "Unexpected error reading PowerPoint state.", ex);
        }
        finally
        {
            ReleaseCom(pres);
            ReleaseCom(ppt);
        }

        return new PresentationState
        {
            MachineName = Environment.MachineName,
            App = "keyboard",
            FileName = "Universal Keyboard Mode (PDF, Browser, Slides)",
            InSlideshow = _keyboardSlideshowActive,
            LaserActive = laserActive
        };
    }

    private CommandResult ExecuteCommandOnSta(string clientId, CommandRequest req)
    {
        dynamic? ppt = null;
        try
        {
            ppt = GetActivePowerPoint();
            bool hasPpt = ppt is not null && (int)ppt!.Presentations.Count > 0;
            bool inPptShow = hasPpt && (int)ppt!.SlideShowWindows.Count > 0;

            switch (req.Action)
            {
                case "start":
                    if (hasPpt)
                    {
                        ppt!.ActivePresentation.SlideShowSettings.Run();
                        return CommandResult.Ok(req.CommandId, "Slideshow started.");
                    }
                    _keyboardSlideshowActive = true;
                    SendKey(0x74); // F5
                    return CommandResult.Ok(req.CommandId, "Sent F5 (Universal Keyboard Mode).");

                case "startCurrent":
                    if (!hasPpt)
                        return CommandResult.Fail(req.CommandId, "Start from current slide requires Microsoft PowerPoint.");

                    var cur = (int)ppt!.ActiveWindow.View.Slide.SlideIndex;
                    var settings = ppt!.ActivePresentation.SlideShowSettings;
                    settings.StartingSlide = cur;
                    settings.EndingSlide = ppt!.ActivePresentation.Slides.Count;
                    settings.Run();
                    return CommandResult.Ok(req.CommandId, $"Started slideshow from slide {cur}.");

                case "end":
                    if (inPptShow)
                        ppt!.SlideShowWindows[1].View.Exit();
                    else
                    {
                        _keyboardSlideshowActive = false;
                        SendKey(0x1B); // Esc
                    }
                    DisableLaserInternal();
                    return CommandResult.Ok(req.CommandId, "Slideshow ended.");

                case "next":
                    if (inPptShow)
                        ppt!.SlideShowWindows[1].View.Next();
                    else
                        SendKey(0x27); // Right Arrow
                    return CommandResult.Ok(req.CommandId, "Next slide.");

                case "prev":
                    if (inPptShow)
                        ppt!.SlideShowWindows[1].View.Previous();
                    else
                        SendKey(0x25); // Left Arrow
                    return CommandResult.Ok(req.CommandId, "Previous slide.");

                case "first":
                    if (inPptShow)
                        ppt!.SlideShowWindows[1].View.First();
                    else
                        SendKey(0x24); // Home
                    return CommandResult.Ok(req.CommandId, "Jumped to first slide.");

                case "goto":
                    if (!inPptShow)
                        return CommandResult.Fail(req.CommandId, "Jump to slide requires an active PowerPoint slideshow.");
                    var targetSlide = req.Slide!.Value;
                    var total = (int)ppt!.SlideShowWindows[1].Presentation.Slides.Count;
                    if (targetSlide > total)
                        return CommandResult.Fail(req.CommandId, $"Slide {targetSlide} is out of range (1-{total}).");
                    ppt!.SlideShowWindows[1].View.GotoSlide(targetSlide);
                    return CommandResult.Ok(req.CommandId, $"Moved to slide {targetSlide}.");

                case "blackScreen":
                    SendKey(0x42); // 'B' key
                    return CommandResult.Ok(req.CommandId, "Toggled blank screen.");

                case "laserToggle":
                    return HandleLaserToggle(clientId, req, ppt, inPptShow);

                case "laserMove":
                    lock (_laserLock)
                    {
                        if (_laserActive && _laserControllerClientId != clientId)
                            return CommandResult.Fail(req.CommandId, "Another device currently controls the laser pointer.");
                        _lastLaserActivity = DateTimeOffset.UtcNow;
                    }
                    if (GetCursorPos(out var pt))
                        SetCursorPos(pt.X + req.Dx, pt.Y + req.Dy);
                    return CommandResult.Ok(req.CommandId, "Cursor moved.");

                case "laserSize":
                    if (req.Size.HasValue)
                        LaserSizeChanged?.Invoke(req.Size.Value);
                    return CommandResult.Ok(req.CommandId, "Laser size updated.");

                case "leftClick":
                    mouse_event(0x0002, 0, 0, 0, UIntPtr.Zero);
                    mouse_event(0x0004, 0, 0, 0, UIntPtr.Zero);
                    return CommandResult.Ok(req.CommandId, "Left click sent.");

                case "rightClick":
                    mouse_event(0x0008, 0, 0, 0, UIntPtr.Zero);
                    mouse_event(0x0010, 0, 0, 0, UIntPtr.Zero);
                    return CommandResult.Ok(req.CommandId, "Right click sent.");

                default:
                    return CommandResult.Fail(req.CommandId, $"Unsupported action '{req.Action}'.");
            }
        }
        catch (COMException ex)
        {
            AppLogger.Warn("PowerPoint", $"Command '{req.Action}' COM error (0x{ex.HResult:X8}): {ex.Message}");
            return CommandResult.Fail(req.CommandId, "PowerPoint is busy or unavailable.");
        }
        catch (Exception ex)
        {
            AppLogger.Error("PowerPoint", $"Command '{req.Action}' failed.", ex);
            return CommandResult.Fail(req.CommandId, "Command execution failed.");
        }
        finally
        {
            ReleaseCom(ppt);
        }
    }

    private CommandResult HandleLaserToggle(string clientId, CommandRequest req, dynamic? ppt, bool inPptShow)
    {
        bool nextActive;
        lock (_laserLock)
        {
            if (_laserActive && _laserControllerClientId is not null && _laserControllerClientId != clientId)
                return CommandResult.Fail(req.CommandId, "Another device currently controls the laser pointer.");

            nextActive = req.Active ?? !_laserActive;
            _laserActive = nextActive;
            _laserControllerClientId = nextActive ? clientId : null;
            _lastLaserActivity = nextActive ? DateTimeOffset.UtcNow : DateTimeOffset.MinValue;
        }

        LaserStateChanged?.Invoke(nextActive);
        if (inPptShow && ppt is not null)
        {
            try
            {
                ppt.SlideShowWindows[1].View.PointerType = nextActive ? 3 : 1;
            }
            catch (COMException) { }
        }

        return CommandResult.Ok(req.CommandId, nextActive ? "Laser pointer enabled." : "Laser pointer disabled.");
    }

    private void DisableLaserInternal()
    {
        bool changed = false;
        lock (_laserLock)
        {
            if (_laserActive)
            {
                _laserActive = false;
                _laserControllerClientId = null;
                changed = true;
            }
        }
        if (changed)
            LaserStateChanged?.Invoke(false);
    }

    private bool RestorePowerPointPointerOnSta()
    {
        dynamic? ppt = null;
        try
        {
            ppt = GetActivePowerPoint();
            if (ppt is not null && (int)ppt.SlideShowWindows.Count > 0)
                ppt.SlideShowWindows[1].View.PointerType = 1;
        }
        catch { }
        finally
        {
            ReleaseCom(ppt);
        }
        return true;
    }

    private string EnsurePresentationCacheDir(dynamic pres)
    {
        var fullName = string.Empty;
        try { fullName = (string)pres.FullName; } catch { }
        if (string.IsNullOrEmpty(fullName))
        {
            try { fullName = (string)pres.Name; } catch { fullName = "unsaved"; }
        }

        long ticks = 0;
        if (File.Exists(fullName))
        {
            try { ticks = File.GetLastWriteTimeUtc(fullName).Ticks; } catch { }
        }

        var rawKey = $"{fullName}|{ticks}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawKey)))[..16].ToLowerInvariant();

        if (_activeCacheKey != hash || _activeCacheDir is null)
        {
            _activeCacheKey = hash;
            _activeCacheDir = Path.Combine(_cacheRoot, hash);
            Directory.CreateDirectory(_activeCacheDir);
            CleanupObsoleteCacheDirs(_activeCacheDir);
        }

        return _activeCacheDir;
    }

    private void CleanupObsoleteCacheDirs(string currentDir)
    {
        try
        {
            foreach (var dir in Directory.GetDirectories(_cacheRoot))
            {
                if (!string.Equals(dir, currentDir, StringComparison.OrdinalIgnoreCase))
                    Directory.Delete(dir, recursive: true);
            }
        }
        catch
        {
            // Best-effort cleanup
        }
    }

    private static string ExtractNotes(dynamic pres, int slideIndex)
    {
        try
        {
            if (slideIndex < 1 || slideIndex > (int)pres.Slides.Count)
                return string.Empty;

            dynamic slide = pres.Slides[slideIndex];
            dynamic notesPage = slide.NotesPage;
            try
            {
                foreach (dynamic shape in notesPage.Shapes)
                {
                    try
                    {
                        if ((int)shape.Type == 14 && (int)shape.PlaceholderFormat.Type == 2)
                        {
                            if ((int)shape.HasTextFrame != 0 && (int)shape.TextFrame.HasText != 0)
                                return (string)shape.TextFrame.TextRange.Text;
                        }
                    }
                    finally
                    {
                        ReleaseCom(shape);
                    }
                }
            }
            finally
            {
                ReleaseCom(notesPage);
                ReleaseCom(slide);
            }
        }
        catch
        {
            // Notes unavailable
        }

        return string.Empty;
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

    private static void ReleaseCom(object? obj)
    {
        if (obj is not null && Marshal.IsComObject(obj))
        {
            try { Marshal.FinalReleaseComObject(obj); } catch { }
        }
    }

    public void Dispose()
    {
        _sta.Dispose();
    }

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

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
