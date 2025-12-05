using System;
using System.IO;
using System.Text;

namespace BWERevitPlugin.Tools.SheetExport.Services
{
    /// <summary>
    /// File-based debug logger for Sheet Export tool
    /// Logs to: %AppData%/Autodesk/Revit/Addins/2024/BWERevitPlugin/Logs/
    /// </summary>
    public static class DebugLogger
    {
        private static string _logFilePath;
        private static readonly object _lock = new object();
        private static bool _isInitialized = false;

        /// <summary>
        /// Log levels
        /// </summary>
        public enum LogLevel
        {
            INFO,
            DEBUG,
            WARNING,
            ERROR
        }

        /// <summary>
        /// Initialize logger (call once at start of export)
        /// </summary>
        public static void Initialize(string toolName = "SheetExport")
        {
            try
            {
                var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                var logFolder = Path.Combine(appData, "Autodesk", "Revit", "Addins", "2024", "BWERevitPlugin", "Logs");

                if (!Directory.Exists(logFolder))
                {
                    Directory.CreateDirectory(logFolder);
                }

                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                var fileName = $"{toolName}_{timestamp}.log";
                _logFilePath = Path.Combine(logFolder, fileName);

                _isInitialized = true;

                // Write initial log entry
                Log(LogLevel.INFO, "=".PadRight(80, '='));
                Log(LogLevel.INFO, $"BWE Sheet Export Tool - Log Started");
                Log(LogLevel.INFO, $"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                Log(LogLevel.INFO, $"Log File: {_logFilePath}");
                Log(LogLevel.INFO, "=".PadRight(80, '='));
            }
            catch (Exception ex)
            {
                // Fallback to Debug.WriteLine if file logging fails
                System.Diagnostics.Debug.WriteLine($"Failed to initialize logger: {ex.Message}");
                _isInitialized = false;
            }
        }

        /// <summary>
        /// Log INFO level message
        /// </summary>
        public static void Info(string message)
        {
            Log(LogLevel.INFO, message);
        }

        /// <summary>
        /// Log DEBUG level message
        /// </summary>
        public static void Debug(string message)
        {
            Log(LogLevel.DEBUG, message);
        }

        /// <summary>
        /// Log WARNING level message
        /// </summary>
        public static void Warning(string message)
        {
            Log(LogLevel.WARNING, message);
        }

        /// <summary>
        /// Log ERROR level message
        /// </summary>
        public static void Error(string message)
        {
            Log(LogLevel.ERROR, message);
        }

        /// <summary>
        /// Log ERROR with exception details
        /// </summary>
        public static void Error(string message, Exception ex)
        {
            var sb = new StringBuilder();
            sb.AppendLine(message);
            sb.AppendLine($"Exception: {ex.GetType().Name}");
            sb.AppendLine($"Message: {ex.Message}");
            sb.AppendLine($"Stack Trace:");
            sb.AppendLine(ex.StackTrace);

            if (ex.InnerException != null)
            {
                sb.AppendLine($"Inner Exception: {ex.InnerException.Message}");
            }

            Log(LogLevel.ERROR, sb.ToString());
        }

        /// <summary>
        /// Core logging method
        /// </summary>
        private static void Log(LogLevel level, string message)
        {
            if (!_isInitialized)
            {
                // Fallback to Debug.WriteLine if logger not initialized
                System.Diagnostics.Debug.WriteLine($"[{level}] {message}");
                return;
            }

            try
            {
                lock (_lock)
                {
                    var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                    var logEntry = $"[{timestamp}] [{level,-7}] {message}";

                    // Write to file
                    File.AppendAllText(_logFilePath, logEntry + Environment.NewLine);

                    // Also write to Debug output for development
                    System.Diagnostics.Debug.WriteLine(logEntry);
                }
            }
            catch (Exception ex)
            {
                // Last resort - write to Debug output only
                System.Diagnostics.Debug.WriteLine($"Logging failed: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Original message: [{level}] {message}");
            }
        }

        /// <summary>
        /// Log a section header for better readability
        /// </summary>
        public static void LogSection(string sectionName)
        {
            Log(LogLevel.INFO, "");
            Log(LogLevel.INFO, $"--- {sectionName} ---");
        }

        /// <summary>
        /// Log export start
        /// </summary>
        public static void LogExportStart(int sheetCount, bool exportPdf, bool exportDwg)
        {
            LogSection("EXPORT STARTED");
            Info($"Total sheets to export: {sheetCount}");
            Info($"Export PDF: {exportPdf}");
            Info($"Export DWG: {exportDwg}");
        }

        /// <summary>
        /// Log sheet processing
        /// </summary>
        public static void LogSheetStart(string sheetNumber, string sheetName, int index, int total)
        {
            Debug($"Processing sheet [{index}/{total}]: {sheetNumber} - {sheetName}");
        }

        /// <summary>
        /// Log sheet success
        /// </summary>
        public static void LogSheetSuccess(string sheetNumber, string format, string fileName)
        {
            Info($"✓ {format} exported successfully: {sheetNumber} → {fileName}");
        }

        /// <summary>
        /// Log sheet failure
        /// </summary>
        public static void LogSheetFailure(string sheetNumber, string format, string errorMessage)
        {
            Error($"✗ {format} export failed: {sheetNumber} - {errorMessage}");
        }

        /// <summary>
        /// Log export completion
        /// </summary>
        public static void LogExportComplete(int successCount, int failedCount, int totalCount, TimeSpan duration)
        {
            LogSection("EXPORT COMPLETED");
            Info($"Total processed: {totalCount}");
            Info($"Successful: {successCount}");
            Info($"Failed: {failedCount}");
            Info($"Duration: {duration.TotalSeconds:F1} seconds");
            Log(LogLevel.INFO, "=".PadRight(80, '='));
        }

        /// <summary>
        /// Log configuration details
        /// </summary>
        public static void LogConfiguration(string exportFolder, string namingPattern)
        {
            LogSection("CONFIGURATION");
            Info($"Export Folder: {exportFolder}");
            Info($"Naming Pattern: {namingPattern}");
        }

        /// <summary>
        /// Get the current log file path
        /// </summary>
        public static string GetLogFilePath()
        {
            return _logFilePath;
        }

        /// <summary>
        /// Check if logger is initialized
        /// </summary>
        public static bool IsInitialized => _isInitialized;

        /// <summary>
        /// Clean up old log files (keep only last 30 days)
        /// </summary>
        public static void CleanupOldLogs()
        {
            try
            {
                if (string.IsNullOrEmpty(_logFilePath))
                    return;

                var logFolder = Path.GetDirectoryName(_logFilePath);
                if (!Directory.Exists(logFolder))
                    return;

                var cutoffDate = DateTime.Now.AddDays(-30);
                var logFiles = Directory.GetFiles(logFolder, "*.log");

                foreach (var file in logFiles)
                {
                    try
                    {
                        var fileInfo = new FileInfo(file);
                        if (fileInfo.CreationTime < cutoffDate)
                        {
                            File.Delete(file);
                            System.Diagnostics.Debug.WriteLine($"Deleted old log file: {file}");
                        }
                    }
                    catch
                    {
                        // Ignore errors deleting individual files
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to cleanup old logs: {ex.Message}");
            }
        }
    }
}