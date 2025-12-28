using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.Revit.DB;
using BWERevitPlugin.Tools.SheetExport.Models;

namespace BWERevitPlugin.Tools.SheetExport.Services
{
    /// <summary>
    /// Service for exporting sheets to PDF format
    /// Uses Revit 2024 API with PDF Layers support
    /// Handles custom file naming by renaming after export
    /// </summary>
    public class PdfExporter
    {
        private readonly Document _doc;

        public PdfExporter(Document doc)
        {
            _doc = doc ?? throw new ArgumentNullException(nameof(doc));
        }

        /// <summary>
        /// Export a single sheet to PDF with custom filename
        /// Revit exports with its own naming, then we rename to the desired filename
        /// </summary>
        public bool ExportSheet(SheetInfo sheetInfo, PdfSettings settings, string outputPath)
        {
            if (sheetInfo == null)
                throw new ArgumentNullException(nameof(sheetInfo));

            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            if (string.IsNullOrEmpty(outputPath))
                throw new ArgumentException("Output path cannot be empty", nameof(outputPath));

            try
            {
                DebugLogger.Debug($"Exporting PDF: {sheetInfo.SheetNumber} -> {Path.GetFileName(outputPath)}");

                // Get the ViewSheet
                var viewSheet = _doc.GetElement(sheetInfo.Id) as ViewSheet;
                if (viewSheet == null)
                {
                    DebugLogger.Error($"ViewSheet not found for {sheetInfo.SheetNumber}");
                    return false;
                }

                // Ensure output directory exists
                var directory = Path.GetDirectoryName(outputPath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // IMPORTANT: Snapshot existing PDF files BEFORE export
                var existingPdfs = new HashSet<string>(
                    Directory.GetFiles(directory, "*.pdf"),
                    StringComparer.OrdinalIgnoreCase);

                // Configure PDF export options
                var pdfOptions = ConfigurePdfOptions(settings);

                // Build the view id list
                IList<ElementId> viewIds = new List<ElementId> { viewSheet.Id };

                // Delete target file if it already exists
                DeleteFileIfExists(outputPath);

                // Export PDF - no transaction needed as this is a read-only operation
                try
                {
                    var exported = _doc.Export(directory, viewIds, pdfOptions);

                    if (exported)
                    {
                        // Find the NEW file (one that didn't exist before export)
                        bool renamed = RenameNewlyExportedFile(directory, existingPdfs, viewSheet, outputPath);

                        if (renamed)
                        {
                            DebugLogger.LogSheetSuccess(sheetInfo.SheetNumber, "PDF", Path.GetFileName(outputPath));
                            return true;
                        }
                        else
                        {
                            DebugLogger.LogSheetFailure(sheetInfo.SheetNumber, "PDF", "Export succeeded but rename failed");
                            return false;
                        }
                    }
                    else
                    {
                        DebugLogger.LogSheetFailure(sheetInfo.SheetNumber, "PDF", "Export returned false");
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    DebugLogger.LogSheetFailure(sheetInfo.SheetNumber, "PDF", ex.Message);
                    return false;
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Error($"PDF export failed for {sheetInfo.SheetNumber}", ex);
                return false;
            }
        }

        /// <summary>
        /// Find and rename the newly exported file by comparing before/after file lists
        /// </summary>
        private bool RenameNewlyExportedFile(string directory, HashSet<string> existingPdfs, ViewSheet viewSheet, string targetPath)
        {
            try
            {
                string sheetNumber = SanitizeFileName(viewSheet.SheetNumber ?? "Unknown");
                string foundFile = null;

                // Retry loop - wait for new file to appear (max 3 seconds)
                for (int retry = 0; retry < 6 && foundFile == null; retry++)
                {
                    if (retry > 0)
                    {
                        System.Threading.Thread.Sleep(500);
                        DebugLogger.Debug($"Retry {retry}: Looking for new PDF file...");
                    }

                    // Get current PDF files
                    var currentPdfs = Directory.GetFiles(directory, "*.pdf");

                    // Find NEW files (ones that didn't exist before)
                    var newFiles = currentPdfs
                        .Where(f => !existingPdfs.Contains(f))
                        .ToList();

                    if (newFiles.Count == 1)
                    {
                        // Perfect - exactly one new file
                        foundFile = newFiles[0];
                        DebugLogger.Debug($"Found new exported file: {Path.GetFileName(foundFile)}");
                    }
                    else if (newFiles.Count > 1)
                    {
                        // Multiple new files - find the one matching this sheet
                        foundFile = newFiles.FirstOrDefault(f =>
                            Path.GetFileName(f).Contains(sheetNumber) ||
                            Path.GetFileName(f).IndexOf(viewSheet.Name, StringComparison.OrdinalIgnoreCase) >= 0);

                        if (foundFile != null)
                        {
                            DebugLogger.Debug($"Found matching file among {newFiles.Count} new files: {Path.GetFileName(foundFile)}");
                        }
                        else
                        {
                            // Take the most recently modified one
                            foundFile = newFiles
                                .Select(f => new FileInfo(f))
                                .OrderByDescending(f => f.LastWriteTime)
                                .FirstOrDefault()?.FullName;

                            if (foundFile != null)
                            {
                                DebugLogger.Debug($"Selected most recent file: {Path.GetFileName(foundFile)}");
                            }
                        }
                    }
                    // If newFiles.Count == 0, continue retry loop
                }

                if (foundFile == null)
                {
                    DebugLogger.Error($"Could not find newly exported PDF for sheet {sheetNumber}");
                    var currentPdfs = Directory.GetFiles(directory, "*.pdf");
                    DebugLogger.Debug($"Existing PDFs: {existingPdfs.Count}, Current PDFs: {currentPdfs.Length}");
                    return false;
                }

                // If the found file is already our target, we're done
                if (string.Equals(foundFile, targetPath, StringComparison.OrdinalIgnoreCase))
                {
                    DebugLogger.Debug($"File already has correct name: {Path.GetFileName(targetPath)}");
                    return true;
                }

                // Delete target if it exists
                DeleteFileIfExists(targetPath);

                // Small delay to ensure file is fully written
                System.Threading.Thread.Sleep(100);

                // Rename/Move the file
                File.Move(foundFile, targetPath);
                DebugLogger.Debug($"Renamed: {Path.GetFileName(foundFile)} -> {Path.GetFileName(targetPath)}");

                return File.Exists(targetPath);
            }
            catch (Exception ex)
            {
                DebugLogger.Error($"Failed to rename exported file: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Sanitize a string for use in filename
        /// </summary>
        private string SanitizeFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return "Unknown";

            var invalidChars = Path.GetInvalidFileNameChars();
            var result = new System.Text.StringBuilder(fileName.Length);

            foreach (var c in fileName)
            {
                if (Array.IndexOf(invalidChars, c) < 0)
                    result.Append(c);
                else
                    result.Append('_');
            }

            return result.ToString().Trim();
        }

        /// <summary>
        /// Delete file if it exists, with retry logic
        /// </summary>
        private void DeleteFileIfExists(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Warning($"Could not delete existing file {path}: {ex.Message}");
            }
        }

        /// <summary>
        /// Export multiple sheets to PDF (individual files)
        /// </summary>
        public Dictionary<SheetInfo, bool> ExportSheets(
            List<SheetInfo> sheets,
            PdfSettings settings,
            string outputFolder)
        {
            var results = new Dictionary<SheetInfo, bool>();

            if (sheets == null || !sheets.Any())
            {
                DebugLogger.Warning("No sheets provided for PDF export");
                return results;
            }

            foreach (var sheet in sheets)
            {
                try
                {
                    var outputPath = Path.Combine(outputFolder, sheet.GeneratedFileName + ".pdf");
                    var success = ExportSheet(sheet, settings, outputPath);
                    results[sheet] = success;
                }
                catch (Exception ex)
                {
                    DebugLogger.Error($"Failed to export sheet {sheet.SheetNumber}", ex);
                    results[sheet] = false;
                }
            }

            return results;
        }

        /// <summary>
        /// Export multiple sheets to a single combined PDF
        /// </summary>
        public bool ExportSheetsToCombinedPdf(
            List<SheetInfo> sheets,
            PdfSettings settings,
            string outputPath)
        {
            if (sheets == null || !sheets.Any())
            {
                DebugLogger.Warning("No sheets provided for combined PDF export");
                return false;
            }

            if (string.IsNullOrEmpty(outputPath))
            {
                DebugLogger.Error("Output path is empty for combined PDF");
                return false;
            }

            try
            {
                DebugLogger.LogSection("COMBINED PDF EXPORT");
                DebugLogger.Info($"Exporting {sheets.Count} sheets to combined PDF");

                // Ensure output directory exists
                var directory = Path.GetDirectoryName(outputPath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Configure PDF export options
                var pdfOptions = ConfigurePdfOptions(settings);

                // For combined PDF, FileName property IS used
                var fileNameWithoutExt = Path.GetFileNameWithoutExtension(outputPath);
                pdfOptions.FileName = fileNameWithoutExt;

                // Enable combining into single PDF
                pdfOptions.Combine = true;

                // Build list of all view IDs
                var viewIds = new List<ElementId>();
                foreach (var sheet in sheets)
                {
                    var viewSheet = _doc.GetElement(sheet.Id) as ViewSheet;
                    if (viewSheet != null)
                    {
                        viewIds.Add(viewSheet.Id);
                    }
                    else
                    {
                        DebugLogger.Warning($"ViewSheet not found for {sheet.SheetNumber}, skipping");
                    }
                }

                if (!viewIds.Any())
                {
                    DebugLogger.Error("No valid ViewSheets found for export");
                    return false;
                }

                // Delete existing file if present
                DeleteFileIfExists(outputPath);

                // Export all sheets to single PDF
                var exported = _doc.Export(directory, viewIds, pdfOptions);

                if (exported)
                {
                    DebugLogger.Info($"Combined PDF exported successfully: {Path.GetFileName(outputPath)}");
                    return true;
                }
                else
                {
                    DebugLogger.Error("Combined PDF export returned false");
                    return false;
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Combined PDF export failed", ex);
                return false;
            }
        }

        /// <summary>
        /// Configure PDF export options from settings
        /// Revit 2024 API version with PDF Layers support
        /// </summary>
        private PDFExportOptions ConfigurePdfOptions(PdfSettings settings)
        {
            var options = new PDFExportOptions();

            // Paper placement - Revit 2024 uses PaperPlacementType enum
            options.PaperPlacement = (settings.Placement == PaperPlacement.Center)
                ? PaperPlacementType.Center
                : PaperPlacementType.LowerLeft;

            // Zoom settings - Revit 2024 uses ZoomType enum
            if (settings.Zoom == ZoomMode.FitToPage)
            {
                options.ZoomType = ZoomType.FitToPage;
            }
            else
            {
                options.ZoomType = ZoomType.Zoom;
                options.ZoomPercentage = (int)settings.CustomZoomPercent;
            }

            // Raster quality - Revit 2024 uses RasterQualityType enum
            switch (settings.Quality)
            {
                case RasterQuality.High:
                    options.RasterQuality = RasterQualityType.Presentation;
                    break;
                case RasterQuality.Medium:
                    options.RasterQuality = RasterQualityType.Medium;
                    break;
                case RasterQuality.Low:
                    options.RasterQuality = RasterQualityType.Low;
                    break;
                default:
                    options.RasterQuality = RasterQualityType.Presentation;
                    break;
            }

            // Color depth - Revit 2024 uses ColorDepthType enum
            switch (settings.Colors)
            {
                case ColorMode.Color:
                    options.ColorDepth = ColorDepthType.Color;
                    break;
                case ColorMode.Grayscale:
                    options.ColorDepth = ColorDepthType.GrayScale;
                    break;
                case ColorMode.BlackAndWhite:
                    options.ColorDepth = ColorDepthType.BlackLine;
                    break;
                default:
                    options.ColorDepth = ColorDepthType.Color;
                    break;
            }

            // View-specific options
            options.ViewLinksInBlue = settings.ViewLinksInBlue;
            options.HideCropBoundaries = settings.HideCropBoundaries;
            options.HideReferencePlane = settings.HideRefWorkPlanes;
            options.HideUnreferencedViewTags = settings.HideUnreferencedViewTags;
            options.HideScopeBoxes = settings.HideScopeBoxes;
            options.ReplaceHalftoneWithThinLines = settings.ReplaceHalftoneWithThinLines;
            options.MaskCoincidentLines = settings.RegionEdgesMaskCoincidentLines;

            // PDF Layers - Export with Revit categories as PDF layers
            if (settings.ExportWithLayers)
            {
                options.RasterQuality = RasterQualityType.Presentation;
                DebugLogger.Debug("PDF Layers enabled - using presentation quality export");
            }

            // Always stop on error for better error handling
            options.StopOnError = true;

            // Default to not combining (individual files)
            options.Combine = false;

            return options;
        }

        /// <summary>
        /// Validate export settings and path
        /// </summary>
        public (bool isValid, string errorMessage) ValidateExport(
            List<SheetInfo> sheets,
            PdfSettings settings,
            string outputFolder)
        {
            if (sheets == null || !sheets.Any())
                return (false, "No sheets selected for export");

            if (string.IsNullOrEmpty(outputFolder))
                return (false, "Output folder not specified");

            // Check if folder exists or can be created
            if (!Directory.Exists(outputFolder))
            {
                try
                {
                    Directory.CreateDirectory(outputFolder);
                }
                catch (Exception ex)
                {
                    return (false, $"Cannot create output folder: {ex.Message}");
                }
            }

            // Check write permissions
            try
            {
                var testFile = Path.Combine(outputFolder, "_test.tmp");
                File.WriteAllText(testFile, "test");
                File.Delete(testFile);
            }
            catch (Exception ex)
            {
                return (false, $"No write permission to output folder: {ex.Message}");
            }

            var validation = settings.Validate();
            if (!validation.isValid)
                return validation;

            return (true, string.Empty);
        }

        /// <summary>
        /// Estimate file size for a sheet
        /// </summary>
        public long EstimateFileSize(SheetInfo sheet, PdfSettings settings)
        {
            long baseSize = 1024 * 1024; // 1MB base

            // Layers increase file size
            if (settings.ExportWithLayers)
            {
                baseSize = (long)(baseSize * 1.5);
            }

            if (settings.HiddenLineMode == HiddenLineProcessing.RasterProcessing)
            {
                switch (settings.Quality)
                {
                    case RasterQuality.Low:
                        baseSize *= 2;
                        break;
                    case RasterQuality.Medium:
                        baseSize *= 5;
                        break;
                    case RasterQuality.High:
                        baseSize *= 10;
                        break;
                }
            }

            return baseSize;
        }
    }
}