using TaskTracker.App.Interfaces;

namespace TaskTracker.App.Services
{
    /// <summary>
    /// Singleton pattern: only one FileLogger instance ever writes to the log file,
    /// avoiding clashing file handles / inconsistent logs across the app.
    /// Thread-safe lazy initialisation via a lock.
    /// </summary>
    public sealed class FileLogger : IAppLogger
    {
        private static FileLogger? _instance;
        private static readonly object _lock = new();
        private readonly string _logFilePath;

        private FileLogger(string logFilePath)
        {
            _logFilePath = logFilePath;
        }

        public static FileLogger GetInstance(string logFilePath = "logs.txt")
        {
            lock (_lock)
            {
                _instance ??= new FileLogger(logFilePath);
            }
            return _instance;
        }

        public void Log(string message)
        {
            try
            {
                string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
                File.AppendAllText(_logFilePath, line + Environment.NewLine);
            }
            catch (IOException ex)
            {
                // Logging must never crash the app - fall back to console.
                Console.WriteLine($"Warning: could not write to log file: {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.WriteLine($"Warning: no permission to write to log file: {ex.Message}");
            }
        }
    }
}
