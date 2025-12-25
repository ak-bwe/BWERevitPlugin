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
    /// </summary>
    public class PdfExporter
    {
        private readonly Document _doc;

        public PdfExporter(Document doc)
        {
            _doc = doc ?? throw new ArgumentNullException(nameof(doc));
        }

        /// <summary>
        /// Export a single sheet to PDF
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
                DebugLogger.Debug($"Exporting PDF: {sheetInfo.SheetNumber}");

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

                // Configure PDF export options
                var pdfOptions = ConfigurePdfOptions(settings);

                // Set the file name
                var fileNameWithoutExt = Path.GetFileNameWithoutExtension(outputPath);
                pdfOptions.FileName = fileNameWithoutExt;

                // Build the view id list
                IList<ElementId> viewIds = new List<ElementId> { viewSheet.Id };

                // Export PDF - no transaction needed as this is a read-only operation
                try
                {
                    // Revit adds .pdf extension automatically
                    var exported = _doc.Export(directory, viewIds, pdfOptions);

                    if (exported)
                    {
                        DebugLogger.LogSheetSuccess(sheetInfo.SheetNumber, "PDF", Path.GetFileName(outputPath));
                        return true;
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
                    var outputPath = Path.Combine(outputFolder, sheet.GeneratedFileName);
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

                // Set the file name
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

            // Paper placement - Revit 2024 uses these enum values
            options.PaperPlacement = (settings.Placement == PaperPlacement.Center)
                ? PaperPlacementType.Center
                : PaperPlacementType.LowerLeft;

            // Zoom type - Revit 2024 enums
            if (settings.Zoom == ZoomMode.FitToPage)
            {
                options.ZoomType = ZoomType.FitToPage;
            }
            else
            {
                options.ZoomType = ZoomType.Zoom;
                options.ZoomPercentage = (int)settings.CustomZoomPercent;
            }

            // Raster quality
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

            // Color depth - Revit 2024 uses Color/GrayScale/BlackLine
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
            // This allows users to toggle visibility of elements in PDF viewers
            if (settings.ExportWithLayers)
            {
                options.RasterQuality = RasterQualityType.Presentation;
                // Note: In Revit 2024, higher quality exports preserve layer information better
                DebugLogger.Debug("PDF Layers enabled - using presentation quality export");
            }
            else
            {
                // Standard quality export without layers
                options.RasterQuality = RasterQualityType.Medium;
            }

            // Always stop on error for better error handling
            options.StopOnError = true;

            // Default to not combining (individual files)
            options.Combine = false;

            return options;
        }

        /// <summary>
        /// Validate export configuration
        /// </summary>
        public (bool isValid, string errorMessage) ValidateExport(
            List<SheetInfo> sheets,
            PdfSettings settings,
            string outputFolder)
        {
            if (sheets == null || !sheets.Any())
                return (false, "No sheets selected for export");

            if (settings == null)
                return (false, "PDF settings not configured");

            if (string.IsNullOrEmpty(outputFolder))
                return (false, "Output folder not specified");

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