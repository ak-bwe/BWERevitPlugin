using System;

namespace BWERevitPlugin.Tools.SheetExport.Models
{
    /// <summary>
    /// DWG export settings using Revit's default layer mapping
    /// </summary>
    public class DwgSettings
    {
        // --- DWG Version ---
        public DwgVersion Version { get; set; }

        // --- Export Scope ---
        public DwgExportScope Scope { get; set; }

        // --- Coordinate System ---
        public DwgCoordinateBase CoordinateBase { get; set; }

        // --- Units ---
        public DwgUnits Units { get; set; }

        // --- Additional Options ---
        public bool ExportLineWeights { get; set; }
        public bool ExportObjectData { get; set; }
        public bool MaintainCoincidentLines { get; set; }

        // --- Paper Size Override (similar to PDF) ---
        public bool OverridePaperSize { get; set; }
        public PaperSize PaperSizeOverride { get; set; }

        public DwgSettings()
        {
            // Default settings
            Version = DwgVersion.V2018;
            Scope = DwgExportScope.CurrentView;
            CoordinateBase = DwgCoordinateBase.Project;
            Units = DwgUnits.MatchProject;

            ExportLineWeights = true;
            ExportObjectData = false;
            MaintainCoincidentLines = false;

            OverridePaperSize = false;
            PaperSizeOverride = PaperSize.Auto;
        }

        /// <summary>
        /// Validate settings
        /// </summary>
        public (bool isValid, string errorMessage) Validate()
        {
            // Basic validation - DWG settings are generally always valid
            return (true, string.Empty);
        }

        /// <summary>
        /// Clone settings
        /// </summary>
        public DwgSettings Clone()
        {
            return new DwgSettings
            {
                Version = this.Version,
                Scope = this.Scope,
                CoordinateBase = this.CoordinateBase,
                Units = this.Units,
                ExportLineWeights = this.ExportLineWeights,
                ExportObjectData = this.ExportObjectData,
                MaintainCoincidentLines = this.MaintainCoincidentLines,
                OverridePaperSize = this.OverridePaperSize,
                PaperSizeOverride = this.PaperSizeOverride
            };
        }

        public override string ToString()
        {
            return $"DWG: {Version}, {Scope}, {CoordinateBase}";
        }
    }

    // --- Enums ---

    public enum DwgVersion
    {
        V2018,
        V2013,
        V2010,
        V2007,
        V2004,
        V2000
    }


    public enum DwgExportScope
    {
        CurrentView,      // Export only the current view/sheet
        AllViews          // Export all views in the document
    }

    public enum DwgCoordinateBase
    {
        Project,          // Use project coordinate system
        Shared,           // Use shared coordinate system
        Internal          // Use Revit internal coordinate system
    }

    public enum DwgUnits
    {
        MatchProject,     // Use project units
        Millimeters,
        Centimeters,
        Meters,
        Inches,
        Feet
    }
}