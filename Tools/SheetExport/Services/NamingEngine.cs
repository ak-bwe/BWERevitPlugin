using System;
using System.Collections.Generic;
using System.Linq;
using BWERevitPlugin.Tools.SheetExport.Models;

namespace BWERevitPlugin.Tools.SheetExport.Services
{
    /// <summary>
    /// Service for generating filenames based on naming rules
    /// </summary>
    public class NamingEngine
    {
        /// <summary>
        /// Generate filenames for all sheets using the provided naming rule
        /// </summary>
        public void GenerateFileNames(List<SheetInfo> sheets, NamingRule namingRule)
        {
            if (sheets == null || !sheets.Any())
            {
                DebugLogger.Warning("No sheets provided for filename generation");
                return;
            }

            if (namingRule == null)
            {
                DebugLogger.Error("Naming rule is null");
                throw new ArgumentNullException(nameof(namingRule));
            }

            DebugLogger.LogSection("GENERATING FILENAMES");
            DebugLogger.Info($"Generating names for {sheets.Count} sheets");
            DebugLogger.Info($"Naming pattern: {namingRule.GetDisplayString()}");

            int successCount = 0;
            int errorCount = 0;

            foreach (var sheet in sheets)
            {
                try
                {
                    sheet.GeneratedFileName = namingRule.GenerateFileName(sheet);
                    successCount++;
                    DebugLogger.Debug($"{sheet.SheetNumber} → {sheet.GeneratedFileName}");
                }
                catch (Exception ex)
                {
                    sheet.GeneratedFileName = $"ERROR_{sheet.SheetNumber}";
                    errorCount++;
                    DebugLogger.Error($"Failed to generate filename for {sheet.SheetNumber}", ex);
                }
            }

            DebugLogger.Info($"Filename generation complete: {successCount} success, {errorCount} errors");
        }

        /// <summary>
        /// Detect duplicate filenames in the collection
        /// </summary>
        public List<DuplicateInfo> DetectDuplicates(List<SheetInfo> sheets)
        {
            DebugLogger.Debug("Checking for duplicate filenames...");

            var duplicates = new List<DuplicateInfo>();

            var groups = sheets.GroupBy(s => s.GeneratedFileName)
                              .Where(g => g.Count() > 1);

            foreach (var group in groups)
            {
                var duplicateInfo = new DuplicateInfo
                {
                    FileName = group.Key,
                    Sheets = group.ToList()
                };
                duplicates.Add(duplicateInfo);
            }

            if (duplicates.Any())
            {
                DebugLogger.Warning($"Found {duplicates.Count} duplicate filename(s):");
                foreach (var dup in duplicates)
                {
                    var sheetNumbers = string.Join(", ", dup.Sheets.Select(s => s.SheetNumber));
                    DebugLogger.Warning($"  '{dup.FileName}' → [{sheetNumbers}]");
                }
            }
            else
            {
                DebugLogger.Debug("No duplicate filenames found");
            }

            return duplicates;
        }

        /// <summary>
        /// Validate filenames for file system compatibility
        /// </summary>
        public List<FilenameValidation> ValidateFilenames(List<SheetInfo> sheets)
        {
            DebugLogger.Debug("Validating filenames...");

            var validations = new List<FilenameValidation>();

            foreach (var sheet in sheets)
            {
                var validation = new FilenameValidation
                {
                    SheetNumber = sheet.SheetNumber,
                    FileName = sheet.GeneratedFileName,
                    IsValid = true,
                    Issues = new List<string>()
                };

                // Check for empty filename
                if (string.IsNullOrWhiteSpace(sheet.GeneratedFileName))
                {
                    validation.IsValid = false;
                    validation.Issues.Add("Filename is empty");
                }

                // Check for invalid characters (should have been sanitized, but double-check)
                var invalidChars = System.IO.Path.GetInvalidFileNameChars();
                if (sheet.GeneratedFileName.IndexOfAny(invalidChars) >= 0)
                {
                    validation.IsValid = false;
                    validation.Issues.Add("Contains invalid characters");
                }

                // Check filename length (Windows limit is 260 total path, reserve 200 for directory)
                if (sheet.GeneratedFileName.Length > 60)
                {
                    validation.IsValid = false;
                    validation.Issues.Add($"Filename too long ({sheet.GeneratedFileName.Length} characters)");
                }

                // Check for reserved Windows names
                var reservedNames = new[] { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4",
                                           "COM5", "COM6", "COM7", "COM8", "COM9", "LPT1", "LPT2",
                                           "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" };
                var nameWithoutExt = System.IO.Path.GetFileNameWithoutExtension(sheet.GeneratedFileName);
                if (reservedNames.Contains(nameWithoutExt.ToUpperInvariant()))
                {
                    validation.IsValid = false;
                    validation.Issues.Add("Uses reserved Windows filename");
                }

                if (!validation.IsValid)
                {
                    validations.Add(validation);
                }
            }

            if (validations.Any())
            {
                DebugLogger.Warning($"Found {validations.Count} invalid filename(s)");
                foreach (var validation in validations)
                {
                    DebugLogger.Warning($"  {validation.SheetNumber}: {string.Join(", ", validation.Issues)}");
                }
            }
            else
            {
                DebugLogger.Debug("All filenames are valid");
            }

            return validations;
        }

        /// <summary>
        /// Generate preview text showing how filenames will be generated
        /// </summary>
        public string GeneratePreviewText(List<SheetInfo> sheets, NamingRule namingRule, int maxSheets = 5)
        {
            if (sheets == null || !sheets.Any())
                return "No sheets available for preview";

            if (namingRule == null || !namingRule.Tokens.Any())
                return "No naming rule defined";

            var preview = new System.Text.StringBuilder();
            preview.AppendLine("Preview of generated filenames:");
            preview.AppendLine();

            var sheetsToPreview = sheets.Take(maxSheets);

            foreach (var sheet in sheetsToPreview)
            {
                try
                {
                    var fileName = namingRule.GenerateFileName(sheet);
                    preview.AppendLine($"{sheet.SheetNumber,-10} → {fileName}");
                }
                catch (Exception ex)
                {
                    preview.AppendLine($"{sheet.SheetNumber,-10} → ERROR: {ex.Message}");
                }
            }

            if (sheets.Count > maxSheets)
            {
                preview.AppendLine($"... and {sheets.Count - maxSheets} more sheets");
            }

            return preview.ToString();
        }

        /// <summary>
        /// Get statistics about the naming pattern
        /// </summary>
        public NamingStatistics GetNamingStatistics(List<SheetInfo> sheets, NamingRule namingRule)
        {
            var stats = new NamingStatistics();

            if (sheets == null || !sheets.Any() || namingRule == null)
                return stats;

            // Generate names temporarily for analysis
            var tempSheets = new List<SheetInfo>();
            foreach (var sheet in sheets)
            {
                var tempSheet = new SheetInfo
                {
                    Id = sheet.Id,
                    SheetNumber = sheet.SheetNumber,
                    SheetName = sheet.SheetName,
                    Parameters = new Dictionary<string, string>(sheet.Parameters)
                };
                tempSheet.GeneratedFileName = namingRule.GenerateFileName(tempSheet);
                tempSheets.Add(tempSheet);
            }

            stats.TotalSheets = tempSheets.Count;
            stats.UniqueNames = tempSheets.Select(s => s.GeneratedFileName).Distinct().Count();
            stats.DuplicateCount = stats.TotalSheets - stats.UniqueNames;
            stats.AverageLength = (int)tempSheets.Average(s => s.GeneratedFileName.Length);
            stats.MinLength = tempSheets.Min(s => s.GeneratedFileName.Length);
            stats.MaxLength = tempSheets.Max(s => s.GeneratedFileName.Length);

            return stats;
        }

        /// <summary>
        /// Suggest alternative naming patterns if duplicates detected
        /// </summary>
        public List<string> SuggestAlternativePatterns(List<SheetInfo> sheets, NamingRule currentRule)
        {
            var suggestions = new List<string>();

            // Get available parameters directly from sheets (no Document needed)
            var availableParamNames = GetAvailableParametersFromSheets(sheets);

            // Suggest adding more specific parameters
            if (currentRule.Tokens.Count < 3)
            {
                suggestions.Add("Add more parameters to make filenames unique (e.g., Sheet Number + Sheet Name + Revision)");
            }

            // Check if Sheet Number is included
            var hasSheetNumber = currentRule.Tokens.Any(t =>
                t.ParameterName.Equals("Sheet Number", StringComparison.OrdinalIgnoreCase));

            if (!hasSheetNumber)
            {
                suggestions.Add("Include 'Sheet Number' parameter for guaranteed uniqueness");
            }

            // Suggest revision if not included
            var hasRevision = currentRule.Tokens.Any(t =>
                t.ParameterName.IndexOf("Revision", StringComparison.OrdinalIgnoreCase) >= 0);

            if (!hasRevision && availableParamNames.Any(p => p.IndexOf("Revision", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                suggestions.Add("Add 'Current Revision' to differentiate between revisions");
            }

            return suggestions;
        }

        /// <summary>
        /// Extract available parameter names from sheets without needing Document
        /// </summary>
        private List<string> GetAvailableParametersFromSheets(List<SheetInfo> sheets)
        {
            if (sheets == null || !sheets.Any())
                return new List<string>();

            return sheets
                .SelectMany(s => s.Parameters.Keys)
                .Distinct()
                .OrderBy(p => p)
                .ToList();
        }
    }

    /// <summary>
    /// Information about duplicate filenames
    /// </summary>
    public class DuplicateInfo
    {
        public string FileName { get; set; }
        public List<SheetInfo> Sheets { get; set; }

        public DuplicateInfo()
        {
            FileName = string.Empty;
            Sheets = new List<SheetInfo>();
        }

        public string GetSheetsDisplay()
        {
            return string.Join(", ", Sheets.Select(s => s.SheetNumber));
        }
    }

    /// <summary>
    /// Validation result for a filename
    /// </summary>
    public class FilenameValidation
    {
        public string SheetNumber { get; set; }
        public string FileName { get; set; }
        public bool IsValid { get; set; }
        public List<string> Issues { get; set; }

        public FilenameValidation()
        {
            SheetNumber = string.Empty;
            FileName = string.Empty;
            IsValid = true;
            Issues = new List<string>();
        }
    }

    /// <summary>
    /// Statistics about naming pattern
    /// </summary>
    public class NamingStatistics
    {
        public int TotalSheets { get; set; }
        public int UniqueNames { get; set; }
        public int DuplicateCount { get; set; }
        public int AverageLength { get; set; }
        public int MinLength { get; set; }
        public int MaxLength { get; set; }

        public override string ToString()
        {
            return $"Total: {TotalSheets}, Unique: {UniqueNames}, Duplicates: {DuplicateCount}, " +
                   $"Length: {MinLength}-{MaxLength} (avg {AverageLength})";
        }
    }
}