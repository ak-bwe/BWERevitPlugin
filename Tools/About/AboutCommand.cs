using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.Attributes;   // ← add this
using BWERevitPlugin.Core;

namespace BWERevitPlugin.Tools.About
{
    /// <summary>About command – shows plugin information.</summary>
    [Transaction(TransactionMode.Manual)]                 // ← add
    [Regeneration(RegenerationOption.Manual)]             // ← add
    public class AboutCommand : BaseToolHandler
    {
        public override string ToolName => "About";

        protected override Result ExecuteInternal()
        {
            try
            {
                using (var aboutDialog = new AboutDialog())
                {
                    aboutDialog.ShowDialog();
                }
                return Result.Succeeded;
            }
            catch (System.Exception ex)
            {
                HandleError(ex, "showing About dialog");
                return Result.Failed;
            }
        }
    }
}
