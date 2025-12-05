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
    /// </summary>
    public class DwgExporter
    {
        private readonly Document _doc;

        public DwgExporter(Document doc)
        {
            _doc = doc ?? throw new ArgumentNullException(nameof(doc));
        }

        /// <summary>
        /// Export a single sheet to DWG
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
                DebugLogger.Debug($"Exporting DWG: {sheetInfo.SheetNumber}");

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

                // Export using transaction
                using (var trans = new Transaction(_doc, "Export DWG"))
                {
                    trans.Start();

                    try
                    {
                        // Export to DWG - Revit adds .dwg extension automatically
                        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(outputPath);
                        var exported = _doc.Export(directory, fileNameWithoutExt, viewIds, dwgOptions);

                        trans.Commit();

                        if (exported)
                        {
                            DebugLogger.LogSheetSuccess(sheetInfo.SheetNumber, "DWG", Path.GetFileName(outputPath));
                            return true;
                        }
                        else
                        {
                            DebugLogger.LogSheetFailure(sheetInfo.SheetNumber, "DWG", "Export returned false");
                            return false;
                        }
                    }
                    catch (Exception ex)
                    {
                        trans.RollBack();
                        DebugLogger.LogSheetFailure(sheetInfo.SheetNumber, "DWG", ex.Message);
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Error($"DWG export failed for {sheetInfo.SheetNumber}", ex);
                return false;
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
                    var outputPath = Path.Combine(outputFolder, sheet.GeneratedFileName.Replace(".pdf", ".dwg"));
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

            // Map to Revit 2024 ACADVersion enum (note: actual values in Revit 2024)
            // Use default version if specific version mapping causes issues
            try
            {
                // Set to a safe default first
                options.FileVersion = ACADVersion.Default;

                // Try to set specific version if available
                // Note: Revit 2024 may have renamed these enums
                // Using reflection to be safe
                var acadVersionType = typeof(ACADVersion);
                var versionField = acadVersionType.GetField(GetACADVersionName(settings.Version));
                if (versionField != null)
                {
                    options.FileVersion = (ACADVersion)versionField.GetValue(null);
                }
            }
            catch
            {
                // Fallback to default
                options.FileVersion = ACADVersion.Default;
            }

            // Colors
            options.Colors = ExportColorMode.TrueColor;

            // Layer mapping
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

            return options;
        }

        /// <summary>
        /// Get ACAD version name for reflection
        /// </summary>
        private string GetACADVersionName(DwgVersion version)
        {
            switch (version)
            {
                case DwgVersion.V2018: return "R2018";
                case DwgVersion.V2013: return "R2013";
                case DwgVersion.V2010: return "R2010";
                case DwgVersion.V2007: return "R2007";
                case DwgVersion.V2004: return "R2004";
                case DwgVersion.V2000: return "R2000";
                default: return "Default";
            }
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
        /// Validate export configuration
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