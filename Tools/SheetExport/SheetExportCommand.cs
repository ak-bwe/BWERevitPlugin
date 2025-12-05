using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BWERevitPlugin.Core;
using BWERevitPlugin.Tools.SheetExport.Services;

namespace BWERevitPlugin.Tools.SheetExport
{
    /// <summary>
    /// Command entry point for BWE Sheet Export Tool
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class SheetExportCommand : BaseToolHandler
    {
        public override string ToolName => "Sheet Export";

        protected override Result ExecuteInternal()
        {
            try
            {
                // Initialize debug logger
                DebugLogger.Initialize("SheetExport");
                DebugLogger.Info($"BWE Sheet Export Tool launched by user");
                DebugLogger.Info($"Document: {Doc.Title}");
                DebugLogger.Info($"Document Path: {Doc.PathName}");

                // Validate document has sheets
                var sheetCollector = new SheetCollector(Doc);
                var stats = sheetCollector.GetSheetStatistics();

                DebugLogger.Info($"Document contains {stats.totalSheets} total sheets ({stats.exportableSheets} exportable)");

                if (stats.totalSheets == 0)
                {
                    ShowWarning("No sheets found in the current document. Please create sheets before using the export tool.");
                    DebugLogger.Warning("No sheets found in document");
                    return Result.Cancelled;
                }

                if (stats.exportableSheets == 0)
                {
                    ShowWarning("All sheets in this document are placeholders. Please add title blocks to sheets before exporting.");
                    DebugLogger.Warning("All sheets are placeholders");
                    return Result.Cancelled;
                }

                // Show the dialog
                DebugLogger.Info("Opening Sheet Export dialog...");

                using (var dialog = new SheetExportDialog(Doc))
                {
                    var result = dialog.ShowDialog();

                    if (result == System.Windows.Forms.DialogResult.OK)
                    {
                        DebugLogger.Info("Dialog completed successfully");
                        return Result.Succeeded;
                    }
                    else
                    {
                        DebugLogger.Info("Dialog cancelled by user");
                        return Result.Cancelled;
                    }
                }
            }
            catch (System.Exception ex)
            {
                DebugLogger.Error("Sheet Export Tool failed", ex);
                HandleError(ex, "opening Sheet Export tool");
                return Result.Failed;
            }
        }
    }
}