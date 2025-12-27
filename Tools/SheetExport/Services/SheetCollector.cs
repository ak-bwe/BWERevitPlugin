using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using BWERevitPlugin.Tools.SheetExport.Models;

namespace BWERevitPlugin.Tools.SheetExport.Services
{
    /// <summary>
    /// Service for collecting and filtering sheets from Revit documents
    /// OPTIMIZED: Uses single bulk queries instead of per-sheet queries
    /// </summary>
    public class SheetCollector
    {
        private readonly Document _doc;
        private List<SheetInfo> _cachedSheets = null;

        // Pre-built lookup dictionaries (built once, used for all sheets)
        private Dictionary<ElementId, Element> _titleBlocksBySheetId = null;
        private Dictionary<ElementId, string> _titleBlockSizesBySheetId = null;
        private Dictionary<ElementId, Revision> _revisionsById = null;

        public SheetCollector(Document doc)
        {
            _doc = doc ?? throw new ArgumentNullException(nameof(doc));
        }

        /// <summary>
        /// Get the Revit Document (needed for transactions in UI)
        /// </summary>
        public Document Document => _doc;

        /// <summary>
        /// Get all sheets in the document - FAST initial load
        /// Uses bulk queries for title blocks and revisions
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
                // STEP 1: Build lookup dictionaries ONCE (this is the key optimization)
                BuildLookupDictionaries();
                DebugLogger.Debug($"Built lookup dictionaries in {sw.ElapsedMilliseconds}ms");

                // STEP 2: Get all ViewSheets in ONE query
                var viewSheets = new FilteredElementCollector(_doc)
                    .OfClass(typeof(ViewSheet))
                    .Cast<ViewSheet>()
                    .Where(s => !s.IsTemplate)
                    .ToList();

                DebugLogger.Debug($"Found {viewSheets.Count} ViewSheets in {sw.ElapsedMilliseconds}ms");

                // STEP 3: Create SheetInfo objects using pre-built lookups (NO per-sheet queries)
                foreach (var sheet in viewSheets)
                {
                    try
                    {
                        var sheetInfo = CreateSheetInfoFast(sheet);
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
        /// Build all lookup dictionaries in bulk - ONE query per element type
        /// This is the key optimization: 2-3 queries total instead of 800+ queries
        /// </summary>
        private void BuildLookupDictionaries()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();

            // QUERY 1: Get ALL title blocks in the document (ONE query)
            _titleBlocksBySheetId = new Dictionary<ElementId, Element>();
            _titleBlockSizesBySheetId = new Dictionary<ElementId, string>();

            var allTitleBlocks = new FilteredElementCollector(_doc)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .WhereElementIsNotElementType()
                .ToElements();

            DebugLogger.Debug($"Found {allTitleBlocks.Count} title blocks in {sw.ElapsedMilliseconds}ms");

            // Build a cache of FamilySymbol names to avoid repeated GetElement calls
            var familySymbolCache = new Dictionary<ElementId, string>();

            foreach (var titleBlock in allTitleBlocks)
            {
                var ownerViewId = titleBlock.OwnerViewId;
                if (ownerViewId != null && ownerViewId != ElementId.InvalidElementId)
                {
                    // Store the title block element
                    if (!_titleBlocksBySheetId.ContainsKey(ownerViewId))
                    {
                        _titleBlocksBySheetId[ownerViewId] = titleBlock;

                        // Pre-compute the size string
                        var size = GetSizeFromTitleBlock(titleBlock, familySymbolCache);
                        _titleBlockSizesBySheetId[ownerViewId] = size;
                    }
                }
            }

            DebugLogger.Debug($"Mapped {_titleBlocksBySheetId.Count} title blocks to sheets in {sw.ElapsedMilliseconds}ms");

            // QUERY 2: Get ALL revisions in the document (ONE query)
            _revisionsById = new Dictionary<ElementId, Revision>();

            var allRevisions = new FilteredElementCollector(_doc)
                .OfClass(typeof(Revision))
                .Cast<Revision>()
                .ToList();

            foreach (var revision in allRevisions)
            {
                _revisionsById[revision.Id] = revision;
            }

            DebugLogger.Debug($"Cached {_revisionsById.Count} revisions in {sw.ElapsedMilliseconds}ms");
        }

        /// <summary>
        /// Extract size string from title block using cached family symbol names
        /// </summary>
        private string GetSizeFromTitleBlock(Element titleBlock, Dictionary<ElementId, string> familySymbolCache)
        {
            try
            {
                var typeId = titleBlock.GetTypeId();
                if (typeId == ElementId.InvalidElementId)
                    return "Unknown";

                // Check cache first
                if (!familySymbolCache.TryGetValue(typeId, out string familyName))
                {
                    var titleBlockType = _doc.GetElement(typeId) as FamilySymbol;
                    familyName = titleBlockType?.Family?.Name ?? "Unknown";
                    familySymbolCache[typeId] = familyName;
                }

                // Extract size from family name
                string[] sizes = { "A0+", "A0", "A1", "A2", "A3", "A4", "A5" };
                foreach (var size in sizes)
                {
                    if (familyName.IndexOf(size, StringComparison.OrdinalIgnoreCase) >= 0)
                        return size;
                }

                // Return truncated family name if no standard size found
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
        /// Create SheetInfo using pre-built lookup dictionaries - NO per-sheet queries
        /// </summary>
        private SheetInfo CreateSheetInfoFast(ViewSheet sheet)
        {
            var info = new SheetInfo
            {
                Id = sheet.Id,
                SheetNumber = sheet.SheetNumber ?? string.Empty,
                SheetName = sheet.Name ?? string.Empty,
                IsPlaceholder = sheet.IsPlaceholder
            };

            // Get size from pre-built dictionary (instant lookup)
            if (_titleBlockSizesBySheetId.TryGetValue(sheet.Id, out string size))
            {
                info.Size = size;
            }
            else
            {
                info.Size = "No Title Block";
            }

            // Get revision using pre-built dictionary (instant lookup)
            info.Revision = GetRevisionFast(sheet);

            return info;
        }

        /// <summary>
        /// Get current revision using pre-built revision cache
        /// </summary>
        private string GetRevisionFast(ViewSheet sheet)
        {
            try
            {
                var revisionIds = sheet.GetAllRevisionIds();
                if (revisionIds.Count > 0)
                {
                    var latestRevisionId = revisionIds[revisionIds.Count - 1];

                    // Use cached revision instead of GetElement call
                    if (_revisionsById.TryGetValue(latestRevisionId, out Revision revision))
                    {
                        return revision.RevisionNumber ?? string.Empty;
                    }
                }
            }
            catch { }

            return string.Empty;
        }

        /// <summary>
        /// Load parameters for all sheets (call when entering Naming tab)
        /// </summary>
        public void LoadAllParameters(List<SheetInfo> sheets)
        {
            DebugLogger.Debug("Loading parameters for sheets...");
            var sw = System.Diagnostics.Stopwatch.StartNew();

            // Pass the pre-built title block dictionary for efficient parameter loading
            foreach (var sheet in sheets)
            {
                if (!sheet.AreParametersLoaded)
                {
                    sheet.LoadParameters(_doc, _titleBlocksBySheetId);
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
                sheet.LoadParameters(_doc, _titleBlocksBySheetId);
            }
        }

        /// <summary>
        /// Clear cached sheets (call if document changes)
        /// </summary>
        public void ClearCache()
        {
            _cachedSheets = null;
            _titleBlocksBySheetId = null;
            _titleBlockSizesBySheetId = null;
            _revisionsById = null;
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

        #region View/Sheet Set Management (CRUD Operations)

        /// <summary>
        /// Create a new View/Sheet Set from selected sheets
        /// Uses robust approach compatible with Revit 2024, 2025, 2026+
        /// Returns the name of the created set, or null if failed
        /// </summary>
        public string CreateViewSheetSet(string setName, List<SheetInfo> sheets)
        {
            if (string.IsNullOrWhiteSpace(setName))
            {
                DebugLogger.Error("Cannot create View/Sheet Set: name is empty");
                return null;
            }

            if (sheets == null || !sheets.Any())
            {
                DebugLogger.Error("Cannot create View/Sheet Set: no sheets provided");
                return null;
            }

            DebugLogger.Info($"Creating View/Sheet Set '{setName}' with {sheets.Count} sheets...");

            try
            {
                using (var trans = new Transaction(_doc, "Create View/Sheet Set"))
                {
                    trans.Start();

                    // Check if a set with this name already exists
                    var existingSet = new FilteredElementCollector(_doc)
                        .OfClass(typeof(ViewSheetSet))
                        .Cast<ViewSheetSet>()
                        .FirstOrDefault(s => s.Name == setName);

                    if (existingSet != null)
                    {
                        DebugLogger.Warning($"View/Sheet Set '{setName}' already exists");
                        trans.RollBack();
                        return null;
                    }

                    // Build the ViewSet with sheets
                    var viewSet = new ViewSet();
                    int addedCount = 0;

                    foreach (var sheetInfo in sheets)
                    {
                        var viewSheet = _doc.GetElement(sheetInfo.Id) as ViewSheet;
                        if (viewSheet != null)
                        {
                            viewSet.Insert(viewSheet);
                            addedCount++;
                        }
                        else
                        {
                            DebugLogger.Warning($"Could not find ViewSheet for {sheetInfo.SheetNumber}");
                        }
                    }

                    if (addedCount == 0)
                    {
                        DebugLogger.Error("No valid sheets could be added to the View/Sheet Set");
                        trans.RollBack();
                        return null;
                    }

                    DebugLogger.Debug($"Added {addedCount} sheets to ViewSet");

                    // Use PrintManager approach with proper error handling
                    bool success = SaveViewSheetSetViaPrintManager(viewSet, setName);

                    if (success)
                    {
                        trans.Commit();
                        DebugLogger.Info($"Successfully created View/Sheet Set '{setName}'");
                        return setName;
                    }
                    else
                    {
                        trans.RollBack();
                        DebugLogger.Error($"Failed to save View/Sheet Set '{setName}'");
                        return null;
                    }
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Error($"Failed to create View/Sheet Set '{setName}'", ex);
                return null;
            }
        }

        /// <summary>
        /// Save ViewSet as a named ViewSheetSet using PrintManager
        /// This is the core method that handles the Revit API quirks
        /// </summary>
        private bool SaveViewSheetSetViaPrintManager(ViewSet viewSet, string setName)
        {
            try
            {
                // Get PrintManager - this can fail if no printer is configured
                PrintManager printManager = _doc.PrintManager;
                if (printManager == null)
                {
                    DebugLogger.Error("PrintManager is not available");
                    return false;
                }

                // CRITICAL: Must set PrintRange to Select before accessing ViewSheetSetting
                // This is required by the Revit API - the error message tells us this!
                printManager.PrintRange = PrintRange.Select;

                ViewSheetSetting viewSheetSetting = printManager.ViewSheetSetting;
                if (viewSheetSetting == null)
                {
                    DebugLogger.Error("ViewSheetSetting is not available");
                    return false;
                }

                // Get the CurrentViewSheetSet and set views
                IViewSheetSet currentSet = viewSheetSetting.CurrentViewSheetSet;

                // Set the views on the current (in-session) set
                currentSet.Views = viewSet;

                // Now save with the new name
                // SaveAs creates a new named ViewSheetSet from the current state
                viewSheetSetting.SaveAs(setName);

                DebugLogger.Debug($"SaveAs completed for '{setName}'");
                return true;
            }
            catch (Autodesk.Revit.Exceptions.InvalidOperationException ex)
            {
                DebugLogger.Error($"InvalidOperationException during SaveAs: {ex.Message}");

                // Try alternative approach - some Revit versions need InSession explicitly
                try
                {
                    return SaveViewSheetSetAlternative(viewSet, setName);
                }
                catch (Exception altEx)
                {
                    DebugLogger.Error($"Alternative approach also failed: {altEx.Message}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Error($"Exception during SaveViewSheetSetViaPrintManager: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Alternative approach for saving ViewSheetSet
        /// Some Revit versions require explicit InSession handling
        /// </summary>
        private bool SaveViewSheetSetAlternative(ViewSet viewSet, string setName)
        {
            DebugLogger.Debug("Trying alternative ViewSheetSet save approach...");

            PrintManager printManager = _doc.PrintManager;

            // CRITICAL: Must set PrintRange to Select
            printManager.PrintRange = PrintRange.Select;

            ViewSheetSetting viewSheetSetting = printManager.ViewSheetSetting;

            // Get the InSession set (the temporary working set)
            // InSession is a property that returns the in-memory working set
            var inSessionSet = viewSheetSetting.InSession;

            // Set the views on the InSession set
            inSessionSet.Views = viewSet;

            // Revert to InSession to make it the active working set
            viewSheetSetting.CurrentViewSheetSet = viewSheetSetting.InSession;

            // Now save with the new name
            viewSheetSetting.SaveAs(setName);

            DebugLogger.Debug($"Alternative SaveAs completed for '{setName}'");
            return true;
        }

        /// <summary>
        /// Add sheets to an existing View/Sheet Set
        /// Returns true if successful
        /// </summary>
        public bool AddToViewSheetSet(string setName, List<SheetInfo> sheetsToAdd)
        {
            if (string.IsNullOrWhiteSpace(setName) || setName == "All")
            {
                DebugLogger.Error("Cannot add to View/Sheet Set: invalid set name");
                return false;
            }

            if (sheetsToAdd == null || !sheetsToAdd.Any())
            {
                DebugLogger.Error("Cannot add to View/Sheet Set: no sheets provided");
                return false;
            }

            DebugLogger.Info($"Adding {sheetsToAdd.Count} sheets to View/Sheet Set '{setName}'...");

            try
            {
                using (var trans = new Transaction(_doc, "Add to View/Sheet Set"))
                {
                    trans.Start();

                    // Find the existing set
                    var existingSet = new FilteredElementCollector(_doc)
                        .OfClass(typeof(ViewSheetSet))
                        .Cast<ViewSheetSet>()
                        .FirstOrDefault(s => s.Name == setName);

                    if (existingSet == null)
                    {
                        DebugLogger.Error($"View/Sheet Set '{setName}' not found");
                        trans.RollBack();
                        return false;
                    }

                    // Build a new ViewSet with existing + new sheets
                    var viewSet = new ViewSet();

                    // Collect existing sheet IDs to avoid duplicates
                    var existingSheetIds = new HashSet<ElementId>();

                    // Add existing sheets
                    foreach (View view in existingSet.Views)
                    {
                        viewSet.Insert(view);
                        existingSheetIds.Add(view.Id);
                    }

                    DebugLogger.Debug($"Existing set has {existingSheetIds.Count} views");

                    // Add new sheets (skip duplicates)
                    int addedCount = 0;
                    foreach (var sheetInfo in sheetsToAdd)
                    {
                        if (existingSheetIds.Contains(sheetInfo.Id))
                        {
                            DebugLogger.Debug($"Sheet {sheetInfo.SheetNumber} already in set, skipping");
                            continue;
                        }

                        var viewSheet = _doc.GetElement(sheetInfo.Id) as ViewSheet;
                        if (viewSheet != null)
                        {
                            viewSet.Insert(viewSheet);
                            addedCount++;
                        }
                    }

                    DebugLogger.Debug($"Adding {addedCount} new sheets to set");

                    if (addedCount == 0)
                    {
                        DebugLogger.Info("All selected sheets are already in the set");
                        trans.RollBack();
                        return true; // Not an error, just nothing to add
                    }

                    // Delete the old set
                    _doc.Delete(existingSet.Id);

                    // Save with the same name using PrintManager
                    bool success = SaveViewSheetSetViaPrintManager(viewSet, setName);

                    if (success)
                    {
                        trans.Commit();
                        DebugLogger.Info($"Successfully added {addedCount} sheets to View/Sheet Set '{setName}'");
                        return true;
                    }
                    else
                    {
                        trans.RollBack();
                        DebugLogger.Error($"Failed to save updated View/Sheet Set '{setName}'");
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Error($"Failed to add sheets to View/Sheet Set '{setName}'", ex);
                return false;
            }
        }

        /// <summary>
        /// Delete a View/Sheet Set
        /// Returns true if successful
        /// </summary>
        public bool DeleteViewSheetSet(string setName)
        {
            if (string.IsNullOrWhiteSpace(setName) || setName == "All")
            {
                DebugLogger.Error("Cannot delete View/Sheet Set: invalid set name");
                return false;
            }

            DebugLogger.Info($"Deleting View/Sheet Set '{setName}'...");

            try
            {
                using (var trans = new Transaction(_doc, "Delete View/Sheet Set"))
                {
                    trans.Start();

                    // Find the set
                    var existingSet = new FilteredElementCollector(_doc)
                        .OfClass(typeof(ViewSheetSet))
                        .Cast<ViewSheetSet>()
                        .FirstOrDefault(s => s.Name == setName);

                    if (existingSet == null)
                    {
                        DebugLogger.Warning($"View/Sheet Set '{setName}' not found");
                        trans.RollBack();
                        return false;
                    }

                    // Delete it
                    _doc.Delete(existingSet.Id);

                    trans.Commit();

                    DebugLogger.Info($"Successfully deleted View/Sheet Set '{setName}'");
                    return true;
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Error($"Failed to delete View/Sheet Set '{setName}'", ex);
                return false;
            }
        }

        /// <summary>
        /// Check if a View/Sheet Set with the given name exists
        /// </summary>
        public bool ViewSheetSetExists(string setName)
        {
            if (string.IsNullOrWhiteSpace(setName) || setName == "All")
                return false;

            try
            {
                var existingSet = new FilteredElementCollector(_doc)
                    .OfClass(typeof(ViewSheetSet))
                    .Cast<ViewSheetSet>()
                    .FirstOrDefault(s => s.Name == setName);

                return existingSet != null;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Get list of existing View/Sheet Set names (excluding "All")
        /// </summary>
        public List<string> GetExistingViewSheetSetNames()
        {
            var names = new List<string>();

            try
            {
                var collector = new FilteredElementCollector(_doc)
                    .OfClass(typeof(ViewSheetSet))
                    .Cast<ViewSheetSet>();

                foreach (var set in collector)
                {
                    if (!string.IsNullOrEmpty(set.Name))
                    {
                        names.Add(set.Name);
                    }
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Warning($"Failed to get View/Sheet Set names: {ex.Message}");
            }

            return names.OrderBy(n => n).ToList();
        }

        #endregion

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

        /// <summary>
        /// Get the pre-built title blocks dictionary (for use by SheetInfo parameter loading)
        /// </summary>
        public Dictionary<ElementId, Element> GetTitleBlocksDictionary()
        {
            if (_titleBlocksBySheetId == null)
            {
                BuildLookupDictionaries();
            }
            return _titleBlocksBySheetId;
        }
    }
}