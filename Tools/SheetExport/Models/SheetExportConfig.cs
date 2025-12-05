using System;
using System.Collections.Generic;
using System.Linq;

namespace BWERevitPlugin.Tools.SheetExport.Models
{
    /// <summary>
    /// Master configuration for sheet export operation
    /// No history or template storage - runtime configuration only
    /// </summary>
    public class SheetExportConfig
    {
        // --- Sheet Selection ---
        public List<SheetInfo> AllSheets { get; set; }

        /// <summary>
        /// Get only selected sheets for export
        /// </summary>
        public List<SheetInfo> SelectedSheets =>
            AllSheets?.Where(s => s.IsSelected).ToList() ?? new List<SheetInfo>();

        // --- Naming Rules ---
        public NamingRule NamingRule { get; set; }

        // --- Export Format Flags ---
        public bool ExportPdf { get; set; }
        public bool ExportDwg { get; set; }

        // --- Format-Specific Settings ---
        public PdfSettings PdfSettings { get; set; }
        public DwgSettings DwgSettings { get; set; }

        // --- Export Path ---
        public string ExportFolder { get; set; }
        public bool SaveInSameFolder { get; set; }
        public bool SaveReportFile { get; set; }
        public string ReportFilePath { get; set; }

        // --- View/Sheet Set Filter ---
        public string SelectedViewSheetSet { get; set; }

        // --- Export Statistics ---
        public int TotalProcessed { get; private set; }
        public int SuccessCount { get; private set; }
        public int FailedCount { get; private set; }
        public DateTime? ExportStartTime { get; private set; }
        public DateTime? ExportEndTime { get; private set; }

        public SheetExportConfig()
        {
            AllSheets = new List<SheetInfo>();
            NamingRule = new NamingRule();
            PdfSettings = new PdfSettings();
            DwgSettings = new DwgSettings();

            ExportPdf = true;
            ExportDwg = false;

            ExportFolder = string.Empty;
            SaveInSameFolder = true;
            SaveReportFile = false;
            ReportFilePath = string.Empty;

            SelectedViewSheetSet = "All";

            ResetStatistics();
        }

        /// <summary>
        /// Validate configuration before export
        /// </summary>
        public (bool isValid, string errorMessage) Validate()
        {
            // Check if any sheets are selected
            if (SelectedSheets.Count == 0)
            {
                return (false, "No sheets selected for export");
            }

            // Check if at least one format is selected
            if (!ExportPdf && !ExportDwg)
            {
                return (false, "Select at least one export format (PDF or DWG)");
            }

            // Check export folder
            if (string.IsNullOrWhiteSpace(ExportFolder))
            {
                return (false, "Export folder must be specified");
            }

            if (!System.IO.Directory.Exists(ExportFolder))
            {
                try
                {
                    System.IO.Directory.CreateDirectory(ExportFolder);
                }
                catch (Exception ex)
                {
                    return (false, $"Cannot create export folder: {ex.Message}");
                }
            }

            // Validate naming rule
            var namingValidation = NamingRule.Validate();
            if (!namingValidation.isValid)
            {
                return (false, $"Naming rule error: {namingValidation.errorMessage}");
            }

            // Validate PDF settings if PDF export enabled
            if (ExportPdf)
            {
                var pdfValidation = PdfSettings.Validate();
                if (!pdfValidation.isValid)
                {
                    return (false, $"PDF settings error: {pdfValidation.errorMessage}");
                }
            }

            // Validate DWG settings if DWG export enabled
            if (ExportDwg)
            {
                var dwgValidation = DwgSettings.Validate();
                if (!dwgValidation.isValid)
                {
                    return (false, $"DWG settings error: {dwgValidation.errorMessage}");
                }
            }

            return (true, string.Empty);
        }

        /// <summary>
        /// Generate file names for all selected sheets
        /// </summary>
        public void GenerateFileNames()
        {
            foreach (var sheet in SelectedSheets)
            {
                try
                {
                    // Generate base filename (without extension)
                    var tempRule = NamingRule.Clone();
                    tempRule.FileExtension = string.Empty; // Remove extension for now
                    sheet.GeneratedFileName = tempRule.GenerateFileName(sheet);
                }
                catch (Exception ex)
                {
                    sheet.GeneratedFileName = $"ERROR_{sheet.SheetNumber}";
                    System.Diagnostics.Debug.WriteLine($"Error generating filename for {sheet.SheetNumber}: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Check for duplicate file names
        /// </summary>
        public List<string> GetDuplicateFileNames()
        {
            var duplicates = SelectedSheets
                .GroupBy(s => s.GeneratedFileName)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            return duplicates;
        }

        /// <summary>
        /// Select all sheets
        /// </summary>
        public void SelectAllSheets()
        {
            foreach (var sheet in AllSheets)
            {
                sheet.IsSelected = true;
            }
        }

        /// <summary>
        /// Deselect all sheets
        /// </summary>
        public void DeselectAllSheets()
        {
            foreach (var sheet in AllSheets)
            {
                sheet.IsSelected = false;
            }
        }

        /// <summary>
        /// Toggle selection state of a sheet
        /// </summary>
        public void ToggleSheetSelection(SheetInfo sheet)
        {
            if (sheet != null)
            {
                sheet.IsSelected = !sheet.IsSelected;
            }
        }

        /// <summary>
        /// Reset export status for all sheets
        /// </summary>
        public void ResetExportStatus()
        {
            foreach (var sheet in AllSheets)
            {
                sheet.ResetStatus();
            }
            ResetStatistics();
        }

        /// <summary>
        /// Reset statistics
        /// </summary>
        private void ResetStatistics()
        {
            TotalProcessed = 0;
            SuccessCount = 0;
            FailedCount = 0;
            ExportStartTime = null;
            ExportEndTime = null;
        }

        /// <summary>
        /// Start export tracking
        /// </summary>
        public void StartExport()
        {
            ResetStatistics();
            ExportStartTime = DateTime.Now;
        }

        /// <summary>
        /// Update statistics after processing a sheet
        /// </summary>
        public void UpdateStatistics(SheetInfo sheet)
        {
            TotalProcessed++;

            switch (sheet.Status)
            {
                case ExportStatus.Success:
                    SuccessCount++;
                    break;
                case ExportStatus.Failed:
                    FailedCount++;
                    break;
            }
        }

        /// <summary>
        /// Complete export tracking
        /// </summary>
        public void CompleteExport()
        {
            ExportEndTime = DateTime.Now;
        }

        /// <summary>
        /// Get export duration
        /// </summary>
        public TimeSpan? GetExportDuration()
        {
            if (ExportStartTime.HasValue && ExportEndTime.HasValue)
            {
                return ExportEndTime.Value - ExportStartTime.Value;
            }
            return null;
        }

        /// <summary>
        /// Get export summary string
        /// </summary>
        public string GetExportSummary()
        {
            var duration = GetExportDuration();
            var durationStr = duration.HasValue
                ? $" in {duration.Value.TotalSeconds:F1}s"
                : string.Empty;

            return $"Exported {SuccessCount} of {SelectedSheets.Count} sheets{durationStr}. " +
                   $"Failed: {FailedCount}";
        }

        /// <summary>
        /// Get folder path for PDF exports
        /// </summary>
        public string GetPdfFolder()
        {
            if (SaveInSameFolder)
                return ExportFolder;
            else
                return System.IO.Path.Combine(ExportFolder, "PDF");
        }

        /// <summary>
        /// Get folder path for DWG exports
        /// </summary>
        public string GetDwgFolder()
        {
            if (SaveInSameFolder)
                return ExportFolder;
            else
                return System.IO.Path.Combine(ExportFolder, "DWG");
        }

        /// <summary>
        /// Create export folders if they don't exist
        /// </summary>
        public void EnsureExportFoldersExist()
        {
            if (ExportPdf)
            {
                var pdfFolder = GetPdfFolder();
                if (!System.IO.Directory.Exists(pdfFolder))
                {
                    System.IO.Directory.CreateDirectory(pdfFolder);
                }
            }

            if (ExportDwg)
            {
                var dwgFolder = GetDwgFolder();
                if (!System.IO.Directory.Exists(dwgFolder))
                {
                    System.IO.Directory.CreateDirectory(dwgFolder);
                }
            }
        }

        public override string ToString()
        {
            return $"{SelectedSheets.Count} sheets | PDF:{ExportPdf} DWG:{ExportDwg} | {ExportFolder}";
        }

        /// <summary>
        /// Clone the naming rule (helper for filename generation)
        /// </summary>
        private NamingRule Clone(NamingRule rule)
        {
            var cloned = new NamingRule
            {
                Separator = rule.Separator,
                FileExtension = rule.FileExtension
            };

            foreach (var token in rule.Tokens)
            {
                cloned.AddToken(token.ParameterName, token.Prefix, token.Suffix);
            }

            return cloned;
        }
    }
}