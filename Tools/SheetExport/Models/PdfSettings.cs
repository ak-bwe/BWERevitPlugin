using System;

namespace BWERevitPlugin.Tools.SheetExport.Models
{
    /// <summary>
    /// PDF export settings matching ProSheets capabilities with optional PDF layers
    /// </summary>
    public class PdfSettings
    {
        // --- Paper Placement ---
        public PaperPlacement Placement { get; set; }
        public double OffsetX { get; set; } // In mm, only used if Placement = Offset
        public double OffsetY { get; set; } // In mm, only used if Placement = Offset

        // --- Zoom ---
        public ZoomMode Zoom { get; set; }
        public double CustomZoomPercent { get; set; } // Only used if Zoom = Custom

        // --- Hidden Line Views ---
        public HiddenLineProcessing HiddenLineMode { get; set; }

        // --- Appearance ---
        public RasterQuality Quality { get; set; }
        public ColorMode Colors { get; set; }

        // --- View Options ---
        public bool ViewLinksInBlue { get; set; }
        public bool HideRefWorkPlanes { get; set; }
        public bool HideUnreferencedViewTags { get; set; }
        public bool HideScopeBoxes { get; set; }
        public bool HideCropBoundaries { get; set; }
        public bool ReplaceHalftoneWithThinLines { get; set; }
        public bool RegionEdgesMaskCoincidentLines { get; set; }

        // --- PDF Layers (BWE Enhancement) ---
        public bool ExportWithLayers { get; set; }

        // --- Paper Size Override ---
        public bool OverridePaperSize { get; set; }
        public PaperSize PaperSizeOverride { get; set; }
        public PaperOrientation OrientationOverride { get; set; }

        public PdfSettings()
        {
            // Default settings matching ProSheets defaults
            Placement = PaperPlacement.Center;
            OffsetX = 0.0;
            OffsetY = 0.0;

            Zoom = ZoomMode.FitToPage;
            CustomZoomPercent = 100.0;

            HiddenLineMode = HiddenLineProcessing.VectorProcessing;

            Quality = RasterQuality.Low;
            Colors = ColorMode.Color;

            ViewLinksInBlue = true;
            HideRefWorkPlanes = true;
            HideUnreferencedViewTags = true;
            HideScopeBoxes = true;
            HideCropBoundaries = true;
            ReplaceHalftoneWithThinLines = false;
            RegionEdgesMaskCoincidentLines = false;

            ExportWithLayers = false; // Off by default for standard flat vector PDF

            OverridePaperSize = false;
            PaperSizeOverride = PaperSize.Auto;
            OrientationOverride = PaperOrientation.Auto;
        }

        /// <summary>
        /// Validate settings
        /// </summary>
        public (bool isValid, string errorMessage) Validate()
        {
            if (Placement == PaperPlacement.Offset)
            {
                if (OffsetX < 0 || OffsetY < 0)
                {
                    return (false, "Offset values cannot be negative");
                }
            }

            if (Zoom == ZoomMode.Custom)
            {
                if (CustomZoomPercent <= 0 || CustomZoomPercent > 1000)
                {
                    return (false, "Custom zoom must be between 1% and 1000%");
                }
            }

            return (true, string.Empty);
        }

        /// <summary>
        /// Clone settings
        /// </summary>
        public PdfSettings Clone()
        {
            return new PdfSettings
            {
                Placement = this.Placement,
                OffsetX = this.OffsetX,
                OffsetY = this.OffsetY,
                Zoom = this.Zoom,
                CustomZoomPercent = this.CustomZoomPercent,
                HiddenLineMode = this.HiddenLineMode,
                Quality = this.Quality,
                Colors = this.Colors,
                ViewLinksInBlue = this.ViewLinksInBlue,
                HideRefWorkPlanes = this.HideRefWorkPlanes,
                HideUnreferencedViewTags = this.HideUnreferencedViewTags,
                HideScopeBoxes = this.HideScopeBoxes,
                HideCropBoundaries = this.HideCropBoundaries,
                ReplaceHalftoneWithThinLines = this.ReplaceHalftoneWithThinLines,
                RegionEdgesMaskCoincidentLines = this.RegionEdgesMaskCoincidentLines,
                ExportWithLayers = this.ExportWithLayers,
                OverridePaperSize = this.OverridePaperSize,
                PaperSizeOverride = this.PaperSizeOverride,
                OrientationOverride = this.OrientationOverride
            };
        }

        public override string ToString()
        {
            return $"PDF: {Colors}, {HiddenLineMode}, Layers={ExportWithLayers}";
        }
    }

    // --- Enums ---

    public enum PaperPlacement
    {
        Center,
        Offset
    }

    public enum ZoomMode
    {
        FitToPage,
        Custom
    }

    public enum HiddenLineProcessing
    {
        VectorProcessing,
        RasterProcessing
    }

    public enum RasterQuality
    {
        Low,      // 72 DPI
        Medium,   // 150 DPI
        High      // 300 DPI
    }

    public enum ColorMode
    {
        Color,
        Grayscale,
        BlackAndWhite
    }

    public enum PaperSize
    {
        Auto,        // Use sheet's defined size
        A0,
        A1,
        A2,
        A3,
        A4,
        A5,
        Letter,
        Tabloid,
        Custom
    }

    public enum PaperOrientation
    {
        Auto,        // Use sheet's defined orientation
        Landscape,
        Portrait
    }
}