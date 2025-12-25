using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;

namespace BWERevitPlugin.Tools.SheetExport.Models
{
    /// <summary>
    /// Represents a single sheet with its metadata, parameters, and export status
    /// </summary>
    public class SheetInfo
    {
        // Core Revit Properties
        public ElementId Id { get; set; }
        public string SheetNumber { get; set; }
        public string SheetName { get; set; }
        public string Revision { get; set; }
        public string Size { get; set; }

        // Additional Metadata
        public bool IsPlaceholder { get; set; }
        public string ViewTemplateName { get; set; }

        // Selection State
        public bool IsSelected { get; set; }

        // Parameter Storage (Key = Parameter Name, Value = Parameter Value as string)
        public Dictionary<string, string> Parameters { get; set; }

        // Export Status
        public ExportStatus Status { get; set; }
        public string StatusMessage { get; set; }

        // Generated Name Preview
        public string GeneratedFileName { get; set; }

        public SheetInfo()
        {
            Parameters = new Dictionary<string, string>();
            IsSelected = false;
            Status = ExportStatus.Pending;
            StatusMessage = string.Empty;
            GeneratedFileName = string.Empty;
        }

        /// <summary>
        /// Create SheetInfo from a Revit ViewSheet
        /// </summary>
        public static SheetInfo FromViewSheet(ViewSheet sheet, Document doc)
        {
            if (sheet == null)
                throw new ArgumentNullException(nameof(sheet));

            var info = new SheetInfo
            {
                Id = sheet.Id,
                SheetNumber = sheet.SheetNumber ?? string.Empty,
                SheetName = sheet.Name ?? string.Empty,
                IsPlaceholder = sheet.IsPlaceholder
            };

            // Get sheet size - try multiple methods
            info.Size = GetSheetSize(sheet, doc);

            // Get current revision
            try
            {
                var revisions = sheet.GetAllRevisionIds();
                if (revisions.Count > 0)
                {
                    var latestRevision = doc.GetElement(revisions[revisions.Count - 1]) as Revision;
                    info.Revision = latestRevision?.RevisionNumber ?? string.Empty;
                }
            }
            catch
            {
                info.Revision = string.Empty;
            }

            // Extract all parameters
            info.ExtractParameters(sheet, doc);

            return info;
        }

        /// <summary>
        /// Get sheet size using multiple detection methods
        /// </summary>
        private static string GetSheetSize(ViewSheet sheet, Document doc)
        {
            try
            {
                var titleBlock = GetTitleBlock(sheet, doc);
                if (titleBlock == null)
                    return "No Title Block";

                // Method 1: Try to get size from title block family/type name
                // This is the most reliable method - title blocks are often named like "A1", "A0 Metric", etc.
                var sizeFromName = GetSizeFromTitleBlockName(titleBlock, doc);
                if (!string.IsNullOrEmpty(sizeFromName))
                    return sizeFromName;

                // Method 2: Try common parameter names for sheet size
                string[] sizeParamNames = new[]
                {
                    "Sheet Size",
                    "Size",
                    "Paper Size",
                    "Format",
                    "Sheet Format",
                    "Title Block Size"
                };

                foreach (var paramName in sizeParamNames)
                {
                    var param = titleBlock.LookupParameter(paramName);
                    if (param != null && param.HasValue)
                    {
                        var value = param.AsString();
                        if (!string.IsNullOrWhiteSpace(value))
                            return value;
                    }
                }

                // Method 3: Try type parameters
                var typeId = titleBlock.GetTypeId();
                if (typeId != ElementId.InvalidElementId)
                {
                    var titleBlockType = doc.GetElement(typeId);
                    if (titleBlockType != null)
                    {
                        foreach (var paramName in sizeParamNames)
                        {
                            var param = titleBlockType.LookupParameter(paramName);
                            if (param != null && param.HasValue)
                            {
                                var value = param.AsString();
                                if (!string.IsNullOrWhiteSpace(value))
                                    return value;
                            }
                        }
                    }
                }

                // Method 4: Calculate from title block dimensions (width x height)
                var sizeFromDimensions = GetSizeFromDimensions(titleBlock, doc);
                if (!string.IsNullOrEmpty(sizeFromDimensions))
                    return sizeFromDimensions;

                return "Unknown";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting sheet size: {ex.Message}");
                return "Unknown";
            }
        }

        /// <summary>
        /// Extract paper size from title block family or type name
        /// Common naming: "A1", "A0 Metric", "A1 Portrait", "24x36", etc.
        /// </summary>
        private static string GetSizeFromTitleBlockName(Element titleBlock, Document doc)
        {
            try
            {
                // Get family name and type name
                var typeId = titleBlock.GetTypeId();
                if (typeId == ElementId.InvalidElementId)
                    return null;

                var titleBlockType = doc.GetElement(typeId) as FamilySymbol;
                if (titleBlockType == null)
                    return null;

                var familyName = titleBlockType.Family?.Name ?? "";
                var typeName = titleBlockType.Name ?? "";

                // Standard ISO sizes to look for
                string[] isoSizes = { "A0", "A1", "A2", "A3", "A4", "A5" };

                // Check type name first (more specific)
                foreach (var size in isoSizes)
                {
                    if (typeName.IndexOf(size, StringComparison.OrdinalIgnoreCase) >= 0)
                        return size;
                }

                // Check family name
                foreach (var size in isoSizes)
                {
                    if (familyName.IndexOf(size, StringComparison.OrdinalIgnoreCase) >= 0)
                        return size;
                }

                // ANSI/Architectural sizes (US)
                string[] ansiSizes = { "ARCH E", "ARCH D", "ARCH C", "ARCH B", "ARCH A",
                                       "ANSI E", "ANSI D", "ANSI C", "ANSI B", "ANSI A",
                                       "36x48", "24x36", "18x24", "12x18", "11x17", "8.5x11",
                                       "Tabloid", "Letter", "Legal" };

                foreach (var size in ansiSizes)
                {
                    if (typeName.IndexOf(size, StringComparison.OrdinalIgnoreCase) >= 0)
                        return size;
                    if (familyName.IndexOf(size, StringComparison.OrdinalIgnoreCase) >= 0)
                        return size;
                }

                // If type name looks like a size indicator, return it cleaned up
                // e.g., "A1 Landscape", "A0-Metric", "24 x 36"
                var cleanTypeName = typeName.Trim();
                if (cleanTypeName.Length <= 20 && !string.IsNullOrWhiteSpace(cleanTypeName))
                {
                    // Check if it starts with a size pattern
                    if (System.Text.RegularExpressions.Regex.IsMatch(cleanTypeName, @"^[A-Za-z]\d|^\d+\s*[xX×]\s*\d+"))
                    {
                        return cleanTypeName;
                    }
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Calculate sheet size from title block bounding box dimensions
        /// </summary>
        private static string GetSizeFromDimensions(Element titleBlock, Document doc)
        {
            try
            {
                // Try to get width and height parameters
                var widthParam = titleBlock.LookupParameter("Sheet Width")
                              ?? titleBlock.LookupParameter("Width");
                var heightParam = titleBlock.LookupParameter("Sheet Height")
                               ?? titleBlock.LookupParameter("Height");

                double widthMm = 0;
                double heightMm = 0;

                if (widthParam != null && heightParam != null &&
                    widthParam.HasValue && heightParam.HasValue)
                {
                    // Convert from internal units (feet) to mm
                    widthMm = widthParam.AsDouble() * 304.8;
                    heightMm = heightParam.AsDouble() * 304.8;
                }
                else
                {
                    // Try bounding box
                    var bbox = titleBlock.get_BoundingBox(null);
                    if (bbox != null)
                    {
                        widthMm = (bbox.Max.X - bbox.Min.X) * 304.8;
                        heightMm = (bbox.Max.Y - bbox.Min.Y) * 304.8;
                    }
                }

                if (widthMm > 0 && heightMm > 0)
                {
                    // Ensure width is the larger dimension for comparison
                    var larger = Math.Max(widthMm, heightMm);
                    var smaller = Math.Min(widthMm, heightMm);

                    // Match to standard sizes (with 5mm tolerance)
                    var detectedSize = MatchToStandardSize(larger, smaller);
                    if (!string.IsNullOrEmpty(detectedSize))
                        return detectedSize;

                    // Return dimensions if no standard match
                    return $"{larger:F0}x{smaller:F0}mm";
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Match dimensions to standard paper sizes
        /// </summary>
        private static string MatchToStandardSize(double largerMm, double smallerMm)
        {
            const double tolerance = 10; // 10mm tolerance

            // ISO A sizes (width x height in mm, landscape orientation)
            var isoSizes = new Dictionary<string, (double w, double h)>
            {
                { "A0", (1189, 841) },
                { "A1", (841, 594) },
                { "A2", (594, 420) },
                { "A3", (420, 297) },
                { "A4", (297, 210) },
                { "A5", (210, 148) }
            };

            foreach (var size in isoSizes)
            {
                if (Math.Abs(largerMm - size.Value.w) < tolerance &&
                    Math.Abs(smallerMm - size.Value.h) < tolerance)
                {
                    return size.Key;
                }
            }

            // ANSI sizes (width x height in mm)
            var ansiSizes = new Dictionary<string, (double w, double h)>
            {
                { "ANSI A (Letter)", (279, 216) },
                { "ANSI B (Tabloid)", (432, 279) },
                { "ANSI C", (559, 432) },
                { "ANSI D", (864, 559) },
                { "ANSI E", (1118, 864) }
            };

            foreach (var size in ansiSizes)
            {
                if (Math.Abs(largerMm - size.Value.w) < tolerance &&
                    Math.Abs(smallerMm - size.Value.h) < tolerance)
                {
                    return size.Key;
                }
            }

            // Architectural sizes (width x height in mm)
            var archSizes = new Dictionary<string, (double w, double h)>
            {
                { "ARCH A", (305, 229) },
                { "ARCH B", (457, 305) },
                { "ARCH C", (610, 457) },
                { "ARCH D", (914, 610) },
                { "ARCH E", (1219, 914) }
            };

            foreach (var size in archSizes)
            {
                if (Math.Abs(largerMm - size.Value.w) < tolerance &&
                    Math.Abs(smallerMm - size.Value.h) < tolerance)
                {
                    return size.Key;
                }
            }

            return null;
        }

        /// <summary>
        /// Extract all parameters from the sheet
        /// </summary>
        private void ExtractParameters(ViewSheet sheet, Document doc)
        {
            if (sheet == null) return;

            // Instance parameters
            foreach (Parameter param in sheet.Parameters)
            {
                if (param?.Definition != null && !string.IsNullOrEmpty(param.Definition.Name))
                {
                    try
                    {
                        var value = GetParameterValueAsString(param);
                        if (!string.IsNullOrEmpty(value))
                        {
                            Parameters[param.Definition.Name] = value;
                        }
                    }
                    catch
                    {
                        // Skip parameters that can't be read
                    }
                }
            }

            // Type parameters (from title block)
            try
            {
                var titleBlock = GetTitleBlock(sheet, doc);
                if (titleBlock != null)
                {
                    // Also add title block instance parameters
                    foreach (Parameter param in titleBlock.Parameters)
                    {
                        if (param?.Definition != null && !string.IsNullOrEmpty(param.Definition.Name))
                        {
                            try
                            {
                                var key = $"[TitleBlock] {param.Definition.Name}";
                                var value = GetParameterValueAsString(param);
                                if (!string.IsNullOrEmpty(value))
                                {
                                    Parameters[key] = value;
                                }
                            }
                            catch
                            {
                                // Skip parameters that can't be read
                            }
                        }
                    }

                    var typeId = titleBlock.GetTypeId();
                    var elementType = doc.GetElement(typeId);

                    if (elementType != null)
                    {
                        foreach (Parameter param in elementType.Parameters)
                        {
                            if (param?.Definition != null && !string.IsNullOrEmpty(param.Definition.Name))
                            {
                                try
                                {
                                    var key = $"[Type] {param.Definition.Name}";
                                    var value = GetParameterValueAsString(param);
                                    if (!string.IsNullOrEmpty(value))
                                    {
                                        Parameters[key] = value;
                                    }
                                }
                                catch
                                {
                                    // Skip parameters that can't be read
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // Title block parameters are optional
            }
        }

        /// <summary>
        /// Get title block element from sheet
        /// </summary>
        private static Element GetTitleBlock(ViewSheet sheet, Document doc)
        {
            var collector = new FilteredElementCollector(doc, sheet.Id)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .WhereElementIsNotElementType();

            foreach (Element elem in collector)
            {
                return elem; // Return first title block
            }

            return null;
        }

        /// <summary>
        /// Convert parameter value to string representation
        /// </summary>
        private string GetParameterValueAsString(Parameter param)
        {
            if (param == null || !param.HasValue)
                return string.Empty;

            try
            {
                switch (param.StorageType)
                {
                    case StorageType.String:
                        return param.AsString() ?? string.Empty;

                    case StorageType.Integer:
                        return param.AsInteger().ToString();

                    case StorageType.Double:
                        // Return as display value (with units)
                        return param.AsValueString() ?? param.AsDouble().ToString("F2");

                    case StorageType.ElementId:
                        var id = param.AsElementId();
                        if (id != null && id != ElementId.InvalidElementId)
                        {
                            // Try to get element name
                            var doc = param.Element?.Document;
                            if (doc != null)
                            {
                                var element = doc.GetElement(id);
                                return element?.Name ?? id.ToString();
                            }
                            return id.ToString();
                        }
                        return string.Empty;

                    default:
                        return string.Empty;
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Display name for UI (Sheet Number - Sheet Name)
        /// </summary>
        public string DisplayName => $"{SheetNumber} - {SheetName}";

        /// <summary>
        /// Get parameter value by name (case-insensitive)
        /// </summary>
        public string GetParameter(string parameterName)
        {
            if (string.IsNullOrEmpty(parameterName))
                return string.Empty;

            // Direct match
            if (Parameters.ContainsKey(parameterName))
                return Parameters[parameterName];

            // Case-insensitive search
            foreach (var kvp in Parameters)
            {
                if (string.Equals(kvp.Key, parameterName, StringComparison.OrdinalIgnoreCase))
                    return kvp.Value;
            }

            return string.Empty;
        }

        /// <summary>
        /// Reset export status
        /// </summary>
        public void ResetStatus()
        {
            Status = ExportStatus.Pending;
            StatusMessage = string.Empty;
        }

        /// <summary>
        /// Mark as export success
        /// </summary>
        public void MarkSuccess(string message = "Export completed")
        {
            Status = ExportStatus.Success;
            StatusMessage = message;
        }

        /// <summary>
        /// Mark as export failed
        /// </summary>
        public void MarkFailed(string message)
        {
            Status = ExportStatus.Failed;
            StatusMessage = message ?? "Export failed";
        }

        /// <summary>
        /// Mark as currently exporting
        /// </summary>
        public void MarkExporting()
        {
            Status = ExportStatus.Exporting;
            StatusMessage = "Exporting...";
        }

        public override string ToString()
        {
            return DisplayName;
        }

        public override bool Equals(object obj)
        {
            if (obj is SheetInfo other)
            {
                return Id.Equals(other.Id);
            }
            return false;
        }

        public override int GetHashCode()
        {
            return Id.GetHashCode();
        }
    }

    /// <summary>
    /// Export status for individual sheets
    /// </summary>
    public enum ExportStatus
    {
        Pending,
        Exporting,
        Success,
        Failed,
        Skipped
    }
}