using System;
using System.Collections.Generic;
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
        // Loaded lazily when needed
        public Dictionary<string, string> Parameters { get; set; }
        private bool _parametersLoaded = false;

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
        /// Create SheetInfo from a Revit ViewSheet - FAST mode for initial load
        /// Only extracts essential data: SheetNumber, SheetName, Size, Revision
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
                IsPlaceholder = sheet.IsPlaceholder,
                _parametersLoaded = false
            };

            // Get sheet size from title block FAMILY name (fast - single query)
            info.Size = GetSheetSizeFromTitleBlockFamily(sheet, doc);

            // Get current revision (fast - direct property access)
            info.Revision = GetCurrentRevision(sheet, doc);

            return info;
        }

        /// <summary>
        /// Get sheet size from title block FAMILY name
        /// Family names contain size like "A3", "A2", "A1", "A0", "A0+"
        /// </summary>
        private static string GetSheetSizeFromTitleBlockFamily(ViewSheet sheet, Document doc)
        {
            try
            {
                // Single query to get title block
                var collector = new FilteredElementCollector(doc, sheet.Id)
                    .OfCategory(BuiltInCategory.OST_TitleBlocks)
                    .WhereElementIsNotElementType();

                var titleBlock = collector.FirstElement();
                if (titleBlock == null)
                    return "No Title Block";

                // Get the family name
                var typeId = titleBlock.GetTypeId();
                if (typeId == ElementId.InvalidElementId)
                    return "Unknown";

                var titleBlockType = doc.GetElement(typeId) as FamilySymbol;
                if (titleBlockType?.Family == null)
                    return "Unknown";

                var familyName = titleBlockType.Family.Name;

                // Extract size from family name
                // Look for patterns like "A0+", "A0", "A1", "A2", "A3", "A4"
                string[] sizes = { "A0+", "A0", "A1", "A2", "A3", "A4", "A5" };

                foreach (var size in sizes)
                {
                    if (familyName.IndexOf(size, StringComparison.OrdinalIgnoreCase) >= 0)
                        return size;
                }

                // If no standard size found, return family name (might be custom)
                // Truncate if too long
                if (familyName.Length > 15)
                    return familyName.Substring(0, 15) + "...";

                return familyName;
            }
            catch
            {
                return "Unknown";
            }
        }

        /// <summary>
        /// Get current revision - fast method
        /// </summary>
        private static string GetCurrentRevision(ViewSheet sheet, Document doc)
        {
            try
            {
                var revisions = sheet.GetAllRevisionIds();
                if (revisions.Count > 0)
                {
                    var latestRevision = doc.GetElement(revisions[revisions.Count - 1]) as Revision;
                    return latestRevision?.RevisionNumber ?? string.Empty;
                }
            }
            catch { }

            return string.Empty;
        }

        /// <summary>
        /// Load full parameters - call this only when needed (e.g., on Naming tab)
        /// </summary>
        public void LoadParameters(Document doc)
        {
            if (_parametersLoaded)
                return;

            var sheet = doc.GetElement(Id) as ViewSheet;
            if (sheet == null)
                return;

            ExtractParameters(sheet, doc);
            _parametersLoaded = true;
        }

        /// <summary>
        /// Check if parameters have been loaded
        /// </summary>
        public bool AreParametersLoaded => _parametersLoaded;

        /// <summary>
        /// Extract all parameters from the sheet - SLOW, only call when needed
        /// </summary>
        private void ExtractParameters(ViewSheet sheet, Document doc)
        {
            if (sheet == null) return;

            // Add basic parameters first
            Parameters["Sheet Number"] = SheetNumber;
            Parameters["Sheet Name"] = SheetName;
            Parameters["Current Revision"] = Revision;
            Parameters["Size"] = Size;

            // Instance parameters from sheet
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

            // Title block parameters
            try
            {
                var titleBlock = GetTitleBlock(sheet, doc);
                if (titleBlock != null)
                {
                    // Title block instance parameters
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
                            catch { }
                        }
                    }

                    // Title block type parameters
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
                                catch { }
                            }
                        }
                    }
                }
            }
            catch { }
        }

        /// <summary>
        /// Get title block element from sheet
        /// </summary>
        private static Element GetTitleBlock(ViewSheet sheet, Document doc)
        {
            var collector = new FilteredElementCollector(doc, sheet.Id)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .WhereElementIsNotElementType();

            return collector.FirstElement();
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
                        return param.AsValueString() ?? param.AsDouble().ToString("F2");

                    case StorageType.ElementId:
                        var id = param.AsElementId();
                        if (id != null && id != ElementId.InvalidElementId)
                        {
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