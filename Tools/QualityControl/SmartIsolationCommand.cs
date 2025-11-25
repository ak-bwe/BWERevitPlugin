using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using BWERevitPlugin.Core;
using RevitDB = Autodesk.Revit.DB;

namespace BWERevitPlugin.Tools.QualityControl
{
    /// <summary>
    /// Smart Isolation Tool - Allows filtering and isolating elements by category, parameter, and values
    /// with support for multiple conditions and various comparison operators
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class SmartIsolationCommand : BaseToolHandler
    {
        public override string ToolName => "Smart Isolation";

        protected override Result ExecuteInternal()
        {
            try
            {
                // Validate that we have an active view
                var activeView = Doc.ActiveView;
                if (activeView == null)
                {
                    ShowWarning("No active view found. Please ensure you have an active view open.");
                    return Result.Cancelled;
                }

                // Check if view supports isolation
                if (!CanIsolateInView(activeView))
                {
                    ShowWarning("Element isolation is not supported in this view type. " +
                              "Please use a plan, section, elevation, or 3D view.");
                    return Result.Cancelled;
                }

                // Show the Smart Isolation dialog
                using (var dialog = new SmartIsolationDialog(Doc))
                {
                    var dialogResult = dialog.ShowDialog();

                    // Return success regardless of dialog result since the tool worked
                    return Result.Succeeded;
                }
            }
            catch (System.Exception ex)
            {
                HandleError(ex, "opening Smart Isolation tool");
                return Result.Failed;
            }
        }

        /// <summary>
        /// Check if the current view supports element isolation
        /// </summary>
        private bool CanIsolateInView(Autodesk.Revit.DB.View view)
        {
            try
            {
                // Most views support isolation, but some special view types don't
                switch (view.ViewType)
                {
                    case RevitDB.ViewType.FloorPlan:
                    case RevitDB.ViewType.CeilingPlan:
                    case RevitDB.ViewType.Elevation:
                    case RevitDB.ViewType.Section:
                    case RevitDB.ViewType.ThreeD:
                    case RevitDB.ViewType.AreaPlan:
                    case RevitDB.ViewType.Detail:
                        return true;

                    case RevitDB.ViewType.DrawingSheet:
                    case RevitDB.ViewType.Schedule:
                    case RevitDB.ViewType.Report:
                    case RevitDB.ViewType.Legend:
                    case RevitDB.ViewType.Walkthrough:
                    case RevitDB.ViewType.Rendering:
                        return false;

                    default:
                        // For unknown view types, assume they support isolation
                        return true;
                }
            }
            catch
            {
                // If we can't determine the view type, assume it supports isolation
                return true;
            }
        }
    }
}