using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Linq;
using Autodesk.Revit.DB;

namespace BWERevitPlugin.Core
{
    /// <summary>
    /// Shared utilities for all BWE tools
    /// </summary>
    public static class Utilities
    {
        // --- File Operations ---

        /// <summary>
        /// Show save file dialog and return selected file path
        /// </summary>
        /// <param name="defaultFileName">Default file name</param>
        /// <param name="filter">File filter (e.g., "CSV files (*.csv)|*.csv")</param>
        /// <param name="initialDirectory">Initial directory to open</param>
        /// <returns>Selected file path or null if canceled</returns>
        public static string ShowSaveFileDialog(string defaultFileName, string filter, string initialDirectory = null)
        {
            using (var saveDialog = new SaveFileDialog())
            {
                saveDialog.FileName = defaultFileName;
                saveDialog.Filter = filter;
                saveDialog.DefaultExt = Path.GetExtension(defaultFileName);
                saveDialog.AddExtension = true;
                saveDialog.CheckPathExists = true;

                if (!string.IsNullOrEmpty(initialDirectory) && Directory.Exists(initialDirectory))
                {
                    saveDialog.InitialDirectory = initialDirectory;
                }

                if (saveDialog.ShowDialog() == DialogResult.OK)
                {
                    return saveDialog.FileName;
                }
            }
            return null;
        }

        /// <summary>
        /// Show open file dialog and return selected file path
        /// </summary>
        /// <param name="filter">File filter</param>
        /// <param name="initialDirectory">Initial directory to open</param>
        /// <param name="multiselect">Allow multiple file selection</param>
        /// <returns>Selected file path(s) or null if canceled</returns>
        public static string[] ShowOpenFileDialog(string filter, string initialDirectory = null, bool multiselect = false)
        {
            using (var openDialog = new OpenFileDialog())
            {
                openDialog.Filter = filter;
                openDialog.Multiselect = multiselect;
                openDialog.CheckFileExists = true;

                if (!string.IsNullOrEmpty(initialDirectory) && Directory.Exists(initialDirectory))
                {
                    openDialog.InitialDirectory = initialDirectory;
                }

                if (openDialog.ShowDialog() == DialogResult.OK)
                {
                    return openDialog.FileNames;
                }
            }
            return null;
        }

        /// <summary>
        /// Write data to CSV file
        /// </summary>
        /// <param name="filePath">Target file path</param>
        /// <param name="headers">CSV column headers</param>
        /// <param name="data">Data rows</param>
        public static void WriteCsvFile(string filePath, string[] headers, List<string[]> data)
        {
            using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
            {
                // Write headers
                writer.WriteLine(string.Join(",", EscapeCsvFields(headers)));

                // Write data rows
                foreach (var row in data)
                {
                    writer.WriteLine(string.Join(",", EscapeCsvFields(row)));
                }
            }
        }

        /// <summary>
        /// Read data from CSV file
        /// </summary>
        /// <param name="filePath">Source file path</param>
        /// <returns>Tuple containing headers and data rows</returns>
        public static (string[] headers, List<string[]> data) ReadCsvFile(string filePath)
        {
            var data = new List<string[]>();
            string[] headers = null;

            using (var reader = new StreamReader(filePath, Encoding.UTF8))
            {
                string line;
                bool isFirstLine = true;

                while ((line = reader.ReadLine()) != null)
                {
                    var fields = ParseCsvLine(line);

                    if (isFirstLine)
                    {
                        headers = fields;
                        isFirstLine = false;
                    }
                    else
                    {
                        data.Add(fields);
                    }
                }
            }

            return (headers ?? new string[0], data);
        }

        /// <summary>
        /// Escape CSV fields (handle commas, quotes, etc.)
        /// </summary>
        private static string[] EscapeCsvFields(string[] fields)
        {
            var escaped = new string[fields.Length];
            for (int i = 0; i < fields.Length; i++)
            {
                var field = fields[i] ?? string.Empty;

                // If field contains comma, quote, or newline, wrap in quotes and escape quotes
                if (field.Contains(",") || field.Contains("\"") || field.Contains("\n") || field.Contains("\r"))
                {
                    escaped[i] = "\"" + field.Replace("\"", "\"\"") + "\"";
                }
                else
                {
                    escaped[i] = field;
                }
            }
            return escaped;
        }

        /// <summary>
        /// Simple CSV line parser
        /// </summary>
        private static string[] ParseCsvLine(string line)
        {
            var fields = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"'); // Escaped quote
                        i++; // Skip next quote
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    fields.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }

            fields.Add(current.ToString());
            return fields.ToArray();
        }

        // --- Timestamp and Naming ---

        /// <summary>
        /// Get current timestamp for default file names
        /// </summary>
        public static string GetTimestamp()
        {
            return DateTime.Now.ToString("yyyyMMdd_HHmmss");
        }

        /// <summary>
        /// Get current date for file names
        /// </summary>
        public static string GetDateStamp()
        {
            return DateTime.Now.ToString("yyyyMMdd");
        }

        /// <summary>
        /// Sanitize filename for use in file system
        /// </summary>
        public static string SanitizeFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return "Untitled";

            var invalidChars = Path.GetInvalidFileNameChars();
            var sanitized = new StringBuilder();

            foreach (char c in fileName)
            {
                if (!invalidChars.Contains(c))
                    sanitized.Append(c);
                else
                    sanitized.Append('_');
            }

            return sanitized.ToString().Trim();
        }

        // --- Path Validation ---

        /// <summary>
        /// Validate that a file path can be written to
        /// </summary>
        public static bool CanWriteToPath(string filePath)
        {
            try
            {
                var directory = Path.GetDirectoryName(filePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Test write access
                var testFile = Path.Combine(directory, Path.GetRandomFileName());
                File.WriteAllText(testFile, "test");
                File.Delete(testFile);

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Get user's desktop path for default save location
        /// </summary>
        public static string GetDesktopPath()
        {
            return Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        }

        /// <summary>
        /// Get user's documents path for default save location
        /// </summary>
        public static string GetDocumentsPath()
        {
            return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        // --- Revit-Specific Utilities ---

        /// <summary>
        /// Get a safe project name for file naming
        /// </summary>
        public static string GetProjectName(Document doc)
        {
            if (doc == null)
                return "Unknown_Project";

            var projectName = doc.Title;
            if (string.IsNullOrEmpty(projectName))
                projectName = Path.GetFileNameWithoutExtension(doc.PathName);
            if (string.IsNullOrEmpty(projectName))
                projectName = "Revit_Project";

            return SanitizeFileName(projectName);
        }

        /// <summary>
        /// Convert Revit internal units (feet) to millimeters
        /// </summary>
        public static double FeetToMm(double feet)
        {
            return feet * 304.8;
        }

        /// <summary>
        /// Convert millimeters to Revit internal units (feet)
        /// </summary>
        public static double MmToFeet(double mm)
        {
            return mm / 304.8;
        }

        /// <summary>
        /// Convert Revit internal units to display units based on document settings
        /// </summary>
        public static double ConvertFromInternalUnits(double internalValue, Document doc)
        {
            try
            {
                // For Revit 2024, we'll use a simplified approach
                // Most common case: convert feet to millimeters
                return FeetToMm(internalValue);
            }
            catch
            {
                // Fallback to feet if unit conversion fails
                return internalValue;
            }
        }

        /// <summary>
        /// Get element type name safely
        /// </summary>
        public static string GetElementTypeName(Element element)
        {
            if (element == null)
                return "Unknown";

            try
            {
                return element.GetType().Name;
            }
            catch
            {
                return "Element";
            }
        }

        /// <summary>
        /// Get element category name safely
        /// </summary>
        public static string GetCategoryName(Element element)
        {
            if (element?.Category == null)
                return "No Category";

            try
            {
                return element.Category.Name;
            }
            catch
            {
                return "Unknown Category";
            }
        }

        // --- Collection Helpers ---

        /// <summary>
        /// Batch process items with progress reporting
        /// </summary>
        public static void ProcessWithProgress<T>(
            IList<T> items,
            Action<T, int, int> processItem,
            string operationName = "Processing",
            int batchSize = 100)
        {
            if (items == null || !items.Any())
                return;

            for (int i = 0; i < items.Count; i++)
            {
                try
                {
                    processItem(items[i], i + 1, items.Count);

                    // Yield control periodically to keep UI responsive
                    if (i % batchSize == 0)
                    {
                        System.Windows.Forms.Application.DoEvents();
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error processing item {i}: {ex.Message}");
                    // Continue with next item
                }
            }
        }

        /// <summary>
        /// Safe string comparison ignoring case and null values
        /// </summary>
        public static bool SafeEquals(string a, string b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Convert bytes to human-readable format
        /// </summary>
        public static string FormatBytes(long bytes)
        {
            string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
            int suffixIndex = 0;
            double size = bytes;

            while (size >= 1024 && suffixIndex < suffixes.Length - 1)
            {
                size /= 1024;
                suffixIndex++;
            }

            return $"{size:F1} {suffixes[suffixIndex]}";
        }
    }
}