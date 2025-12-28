using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.Revit.DB;
using BWERevitPlugin.Tools.SheetExport.Models;

namespace BWERevitPlugin.Tools.SheetExport.Services
{
    /// <summary>
    /// Service for exporting sheets to DWG format
    /// Uses Revit 2024 API enums and properties
    /// Handles custom file naming by renaming after export
    /// </summary>
    public class DwgExporter
    {
        private readonly Document _doc;

        public DwgExporter(Document doc)
        {
            _doc = doc ?? throw new ArgumentNullException(nameof(doc));
        }

        /// <summary>
        /// Export a single sheet to DWG with custom filename
        /// Revit exports with its own naming, then we rename to the desired filename
        /// </summary>
        public bool ExportSheet(SheetInfo sheetInfo, DwgSettings settings, string outputPath)
        {
            if (sheetInfo == null)
                throw new ArgumentNullException(nameof(sheetInfo));

            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            if (string.IsNullOrEmpty(outputPath))
                throw new ArgumentException("Output path cannot be empty", nameof(outputPath));

            try
            {
                DebugLogger.Debug($"Exporting DWG: {sheetInfo.SheetNumber} -> {Path.GetFileName(outputPath)}");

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

                // Configure DWG export options
                var dwgOptions = ConfigureDwgOptions(settings);

                // Create list of view IDs for export
                var viewIds = new List<ElementId> { viewSheet.Id };

                // Delete existing file if present
                DeleteFileIfExists(outputPath);

                // Export DWG - no transaction needed as this is a read-only operation
                try
                {
                    // DWG export uses a prefix/filename approach
                    // Revit appends sheet info to create: {prefix} - Sheet - {SheetNumber} - {SheetName}.dwg
                    var tempPrefix = $"BWE_TEMP_{Guid.NewGuid():N}";
                    var exported = _doc.Export(directory, tempPrefix, viewIds, dwgOptions);

                    if (exported)
                    {
                        // Find and rename the exported file
                        bool renamed = RenameExportedFile(directory, tempPrefix, viewSheet, outputPath);

                        if (renamed)
                        {
                            DebugLogger.LogSheetSuccess(sheetInfo.SheetNumber, "DWG", Path.GetFileName(outputPath));
                            return true;
                        }
                        else
                        {
                            DebugLogger.LogSheetFailure(sheetInfo.SheetNumber, "DWG", "Export succeeded but rename failed");
                            return false;
                        }
                    }
                    else
                    {
                        DebugLogger.LogSheetFailure(sheetInfo.SheetNumber, "DWG", "Export returned false");
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    DebugLogger.LogSheetFailure(sheetInfo.SheetNumber, "DWG", ex.Message);
                    return false;
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Error($"DWG export failed for {sheetInfo.SheetNumber}", ex);
                return false;
            }
        }

        /// <summary>
        /// Rename the exported file from Revit's name to our custom name
        /// </summary>
        private bool RenameExportedFile(string directory, string tempPrefix, ViewSheet viewSheet, string targetPath)
        {
            try
            {
                string sheetNumber = SanitizeFileName(viewSheet.SheetNumber ?? "Unknown");
                string sheetName = SanitizeFileName(viewSheet.Name ?? "Unnamed");

                // Find the exported file - Revit creates files with patterns like:
                // {prefix} - Sheet - {SheetNumber} - {SheetName}.dwg
                // or just {prefix}.dwg for single exports
                var possiblePatterns = new List<string>
                {
                    $"{tempPrefix}*.dwg",
                    $"*{sheetNumber}*.dwg"
                };

                string foundFile = null;

                // First try to find by temp prefix (most reliable)
                var matchingFiles = Directory.GetFiles(directory, $"{tempPrefix}*.dwg");
                if (matchingFiles.Length > 0)
                {
                    foundFile = matchingFiles[0];
                    DebugLogger.Debug($"Found exported file by prefix: {Path.GetFileName(foundFile)}");
                }

                // If not found, look for recent files with sheet number
                if (foundFile == null)
                {
                    var recentDwg = FindMostRecentDwg(directory, sheetNumber, sheetName);
                    if (recentDwg != null)
                    {
                        foundFile = recentDwg;
                        DebugLogger.Debug($"Found exported file by recent search: {Path.GetFileName(recentDwg)}");
                    }
                }

                if (foundFile == null)
                {
                    DebugLogger.Error($"Could not find exported DWG for sheet {sheetNumber}");
                    // List files in directory for debugging
                    var dwgFiles = Directory.GetFiles(directory, "*.dwg");
                    DebugLogger.Debug($"DWG files in directory: {string.Join(", ", dwgFiles.Select(Path.GetFileName))}");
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
        /// Find the most recently created DWG that matches the sheet
        /// </summary>
        private string FindMostRecentDwg(string directory, string sheetNumber, string sheetName)
        {
            try
            {
                var dwgFiles = Directory.GetFiles(directory, "*.dwg")
                    .Select(f => new FileInfo(f))
                    .Where(f => f.CreationTime > DateTime.Now.AddMinutes(-1)) // Created in last minute
                    .Where(f => f.Name.Contains(sheetNumber) || f.Name.Contains(sheetName))
                    .OrderByDescending(f => f.CreationTime)
                    .FirstOrDefault();

                return dwgFiles?.FullName;
            }
            catch
            {
                return null;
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
        /// Export multiple sheets to DWG
        /// </summary>
        public Dictionary<SheetInfo, bool> ExportSheets(
            List<SheetInfo> sheets,
            DwgSettings settings,
            string outputFolder)
        {
            var results = new Dictionary<SheetInfo, bool>();

            if (sheets == null || !sheets.Any())
            {
                DebugLogger.Warning("No sheets provided for DWG export");
                return results;
            }

            foreach (var sheet in sheets)
            {
                try
                {
                    var outputPath = Path.Combine(outputFolder, sheet.GeneratedFileName + ".dwg");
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
        /// Configure DWG export options from settings
        /// Revit 2024 API version
        /// </summary>
        private DWGExportOptions ConfigureDwgOptions(DwgSettings settings)
        {
            var options = new DWGExportOptions();

            // Map to Revit 2024 ACADVersion enum
            options.FileVersion = MapToACADVersion(settings.Version);

            // Colors
            options.Colors = ExportColorMode.TrueColor;

            // Layer mapping - use default AIA standard
            options.LayerMapping = "AIA";

            // Line weight scaling
            options.LineScaling = settings.ExportLineWeights
                ? LineScaling.ModelSpace
                : LineScaling.PaperSpace;

            // Property overrides
            options.PropOverrides = settings.ExportObjectData
                ? PropOverrideMode.ByEntity
                : PropOverrideMode.ByLayer;

            // Solid export
            options.ExportOfSolids = SolidGeometry.Polymesh;

            // Units
            options.TargetUnit = GetExportUnit(settings.Units);

            // Shared coordinates
            options.SharedCoords = (settings.CoordinateBase == DwgCoordinateBase.Shared);

            // Merge views into single file
            options.MergedViews = true;

            return options;
        }

        /// <summary>
        /// Map units to ExportUnit enum
        /// </summary>
        private ExportUnit GetExportUnit(DwgUnits units)
        {
            switch (units)
            {
                case DwgUnits.MatchProject:
                    return ExportUnit.Default;
                case DwgUnits.Millimeters:
                    return ExportUnit.Millimeter;
                case DwgUnits.Centimeters:
                    return ExportUnit.Centimeter;
                case DwgUnits.Meters:
                    return ExportUnit.Meter;
                case DwgUnits.Inches:
                    return ExportUnit.Inch;
                case DwgUnits.Feet:
                    return ExportUnit.Foot;
                default:
                    return ExportUnit.Default;
            }
        }

        /// <summary>
        /// Map internal DwgVersion enum to Revit's ACADVersion
        /// </summary>
        private ACADVersion MapToACADVersion(DwgVersion version)
        {
            switch (version)
            {
                
                case DwgVersion.V2007:
                    return ACADVersion.R2007;
                case DwgVersion.V2010:
                    return ACADVersion.R2010;
                case DwgVersion.V2013:
                    return ACADVersion.R2013;
                case DwgVersion.V2018:
                default:
                    return ACADVersion.R2018;
            }
        }

        /// <summary>
        /// Validate export settings and path
        /// </summary>
        public (bool isValid, string errorMessage) ValidateExport(
            List<SheetInfo> sheets,
            DwgSettings settings,
            string outputFolder)
        {
            if (sheets == null || !sheets.Any())
                return (false, "No sheets selected for export");

            if (settings == null)
                return (false, "DWG settings not configured");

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

            return (true, string.Empty);
        }

        /// <summary>
        /// Estimate file size for a sheet
        /// </summary>
        public long EstimateFileSize(SheetInfo sheet, DwgSettings settings)
        {
            long baseSize = 5 * 1024 * 1024; // 5MB base

            if (settings.Version == DwgVersion.V2000 || settings.Version == DwgVersion.V2004)
            {
                baseSize = (long)(baseSize * 0.8);
            }

            return baseSize;
        }
    }
}