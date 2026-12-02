namespace BeamDeck.Desktop.Services;

public static class AppLogger
{
    private static readonly object LockObj = new();
    private static readonly string LogFilePath;

    static AppLogger()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BeamDeck",
            "logs");
        Directory.CreateDirectory(dir);
        LogFilePath = Path.Combine(dir, "beamdeck.log");
    }

    public static void Info(string category, string message) => Write("INFO", category, message);
    public static void Warn(string category, string message) => Write("WARN", category, message);
    public static void Error(string category, string message, Exception? ex = null) =>
        Write("ERROR", category, ex is null ? message : $"{message} | {ex.GetType().Name}: {ex.Message}");

    private static void Write(string level, string category, string message)
    {
        var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] [{category}] {message}";
        lock (LockObj)
        {
            try
            {
                if (File.Exists(LogFilePath) && new FileInfo(LogFilePath).Length > 2 * 1024 * 1024)
                {
                    var backup = LogFilePath + ".old";
                    File.Move(LogFilePath, backup, overwrite: true);
                }
                File.AppendAllText(LogFilePath, line + Environment.NewLine);
            }
            catch
            {
                // Never crash caller due to log file lock
            }
        }
        Console.WriteLine(line);
    }
}
