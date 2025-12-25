using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using BWERevitPlugin.Tools.SheetExport.Models;

namespace BWERevitPlugin.Tools.SheetExport.Services
{
    /// <summary>
    /// Service for collecting and filtering sheets from Revit documents
    /// Optimized for fast initial load
    /// </summary>
    public class SheetCollector
    {
        private readonly Document _doc;
        private List<SheetInfo> _cachedSheets = null;

        public SheetCollector(Document doc)
        {
            _doc = doc ?? throw new ArgumentNullException(nameof(doc));
        }

        /// <summary>
        /// Get all sheets in the document - FAST initial load
        /// </summary>
        public List<SheetInfo> GetAllSheets()
        {
            // Return cached sheets if available
            if (_cachedSheets != null)
                return _cachedSheets;

            DebugLogger.LogSection("COLLECTING SHEETS");
            DebugLogger.Info("Retrieving all sheets from document...");

            var sheets = new List<SheetInfo>();
            var sw = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                var collector = new FilteredElementCollector(_doc)
                    .OfClass(typeof(ViewSheet))
                    .Cast<ViewSheet>()
                    .Where(s => !s.IsTemplate)
                    .ToList(); // Execute query once

                DebugLogger.Debug($"Found {collector.Count} ViewSheets in {sw.ElapsedMilliseconds}ms");

                foreach (var sheet in collector)
                {
                    try
                    {
                        // Fast load - only essential properties
                        var sheetInfo = SheetInfo.FromViewSheet(sheet, _doc);
                        sheets.Add(sheetInfo);
                    }
                    catch (Exception ex)
                    {
                        DebugLogger.Warning($"Failed to process sheet {sheet.SheetNumber}: {ex.Message}");
                    }
                }

                sw.Stop();
                DebugLogger.Info($"Successfully collected {sheets.Count} sheets in {sw.ElapsedMilliseconds}ms");
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Failed to collect sheets", ex);
                throw;
            }

            _cachedSheets = sheets.OrderBy(s => s.SheetNumber).ToList();
            return _cachedSheets;
        }

        /// <summary>
        /// Load parameters for all sheets (call when entering Naming tab)
        /// </summary>
        public void LoadAllParameters(List<SheetInfo> sheets)
        {
            DebugLogger.Debug("Loading parameters for sheets...");
            var sw = System.Diagnostics.Stopwatch.StartNew();

            foreach (var sheet in sheets)
            {
                if (!sheet.AreParametersLoaded)
                {
                    sheet.LoadParameters(_doc);
                }
            }

            sw.Stop();
            DebugLogger.Debug($"Loaded parameters for {sheets.Count} sheets in {sw.ElapsedMilliseconds}ms");
        }

        /// <summary>
        /// Load parameters for selected sheets only (more efficient)
        /// </summary>
        public void LoadParametersForSelected(List<SheetInfo> sheets)
        {
            var selected = sheets.Where(s => s.IsSelected && !s.AreParametersLoaded).ToList();

            if (!selected.Any())
                return;

            DebugLogger.Debug($"Loading parameters for {selected.Count} selected sheets...");

            foreach (var sheet in selected)
            {
                sheet.LoadParameters(_doc);
            }
        }

        /// <summary>
        /// Clear cached sheets (call if document changes)
        /// </summary>
        public void ClearCache()
        {
            _cachedSheets = null;
        }

        /// <summary>
        /// Get all View/Sheet Sets in the document
        /// </summary>
        public List<string> GetViewSheetSets()
        {
            DebugLogger.Debug("Retrieving View/Sheet Sets...");

            var sets = new List<string> { "All" };

            try
            {
                var collector = new FilteredElementCollector(_doc)
                    .OfClass(typeof(ViewSheetSet));

                foreach (ViewSheetSet set in collector)
                {
                    if (!string.IsNullOrEmpty(set.Name))
                    {
                        sets.Add(set.Name);
                    }
                }

                DebugLogger.Debug($"Found {sets.Count - 1} View/Sheet Sets");
            }
            catch (Exception ex)
            {
                DebugLogger.Warning($"Failed to retrieve View/Sheet Sets: {ex.Message}");
            }

            return sets;
        }

        /// <summary>
        /// Get sheets in a specific View/Sheet Set
        /// Uses cached sheets - does not reload
        /// </summary>
        public List<SheetInfo> GetSheetsInViewSet(string viewSetName)
        {
            if (string.IsNullOrEmpty(viewSetName) || viewSetName == "All")
            {
                return GetAllSheets();
            }

            DebugLogger.Debug($"Filtering sheets by View/Sheet Set: {viewSetName}");

            try
            {
                var viewSet = new FilteredElementCollector(_doc)
                    .OfClass(typeof(ViewSheetSet))
                    .Cast<ViewSheetSet>()
                    .FirstOrDefault(s => s.Name == viewSetName);

                if (viewSet == null)
                {
                    DebugLogger.Warning($"View/Sheet Set not found: {viewSetName}");
                    return new List<SheetInfo>();
                }

                var sheetIds = new HashSet<ElementId>();
                foreach (var view in viewSet.Views)
                {
                    if (view is ViewSheet sheet)
                    {
                        sheetIds.Add(sheet.Id);
                    }
                }

                // Use cached sheets
                var allSheets = GetAllSheets();
                var filteredSheets = allSheets.Where(s => sheetIds.Contains(s.Id)).ToList();

                DebugLogger.Debug($"Found {filteredSheets.Count} sheets in View/Sheet Set");
                return filteredSheets;
            }
            catch (Exception ex)
            {
                DebugLogger.Error($"Failed to filter sheets by View/Sheet Set", ex);
                return new List<SheetInfo>();
            }
        }

        /// <summary>
        /// Filter sheets by search text (sheet number or name)
        /// </summary>
        public List<SheetInfo> FilterSheetsBySearch(List<SheetInfo> sheets, string searchText)
        {
            if (string.IsNullOrWhiteSpace(searchText))
                return sheets;

            var search = searchText.Trim().ToLowerInvariant();

            return sheets.Where(s =>
                s.SheetNumber.ToLowerInvariant().Contains(search) ||
                s.SheetName.ToLowerInvariant().Contains(search)
            ).ToList();
        }

        /// <summary>
        /// Get sheets that are placeholder sheets
        /// </summary>
        public List<SheetInfo> GetPlaceholderSheets(List<SheetInfo> sheets)
        {
            return sheets.Where(s => s.IsPlaceholder).ToList();
        }

        /// <summary>
        /// Get sheets that are not placeholder sheets
        /// </summary>
        public List<SheetInfo> GetNonPlaceholderSheets(List<SheetInfo> sheets)
        {
            return sheets.Where(s => !s.IsPlaceholder).ToList();
        }

        /// <summary>
        /// Filter sheets by size
        /// </summary>
        public List<SheetInfo> FilterSheetsBySize(List<SheetInfo> sheets, string size)
        {
            if (string.IsNullOrWhiteSpace(size))
                return sheets;

            return sheets.Where(s =>
                s.Size.Equals(size, StringComparison.OrdinalIgnoreCase)
            ).ToList();
        }

        /// <summary>
        /// Get all unique sheet sizes in the collection
        /// </summary>
        public List<string> GetUniqueSizes(List<SheetInfo> sheets)
        {
            return sheets
                .Select(s => s.Size)
                .Where(size => !string.IsNullOrEmpty(size))
                .Distinct()
                .OrderBy(size => size)
                .ToList();
        }

        /// <summary>
        /// Get ViewSheet element from SheetInfo
        /// </summary>
        public ViewSheet GetViewSheet(SheetInfo sheetInfo)
        {
            if (sheetInfo == null)
                throw new ArgumentNullException(nameof(sheetInfo));

            return _doc.GetElement(sheetInfo.Id) as ViewSheet;
        }

        /// <summary>
        /// Get ViewSheet elements from multiple SheetInfo objects
        /// </summary>
        public List<ViewSheet> GetViewSheets(List<SheetInfo> sheetInfos)
        {
            var viewSheets = new List<ViewSheet>();

            foreach (var sheetInfo in sheetInfos)
            {
                try
                {
                    var viewSheet = GetViewSheet(sheetInfo);
                    if (viewSheet != null)
                    {
                        viewSheets.Add(viewSheet);
                    }
                }
                catch (Exception ex)
                {
                    DebugLogger.Warning($"Failed to get ViewSheet for {sheetInfo.SheetNumber}: {ex.Message}");
                }
            }

            return viewSheets;
        }

        /// <summary>
        /// Validate that sheets still exist in the document
        /// </summary>
        public List<SheetInfo> ValidateSheets(List<SheetInfo> sheets)
        {
            var validSheets = new List<SheetInfo>();

            foreach (var sheet in sheets)
            {
                try
                {
                    var element = _doc.GetElement(sheet.Id);
                    if (element != null && element is ViewSheet)
                    {
                        validSheets.Add(sheet);
                    }
                    else
                    {
                        DebugLogger.Warning($"Sheet no longer exists: {sheet.SheetNumber}");
                    }
                }
                catch
                {
                    DebugLogger.Warning($"Failed to validate sheet: {sheet.SheetNumber}");
                }
            }

            return validSheets;
        }

        /// <summary>
        /// Get document statistics - uses cache
        /// </summary>
        public (int totalSheets, int placeholderSheets, int exportableSheets) GetSheetStatistics()
        {
            var allSheets = GetAllSheets();
            var placeholders = GetPlaceholderSheets(allSheets);
            var exportable = GetNonPlaceholderSheets(allSheets);

            return (allSheets.Count, placeholders.Count, exportable.Count);
        }
    }
}