using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BWERevitPlugin.Core;

namespace BWERevitPlugin.Core
{
    /// <summary>
    /// Command to show MCP server status
    /// </summary>
    [Transaction(TransactionMode.ReadOnly)]
    public class MCPStatusCommand : BaseToolHandler
    {
        public override string ToolName => "MCP Status";

        protected override Result ExecuteInternal()
        {
            try
            {
                var statusMessage = "BWE Revit Plugin MCP Integration Status:\n\n" +
                    "• MCP Socket Server: Running on port 8080\n" +
                    "• Protocol: JSON-RPC over TCP\n" +
                    "• Client: Designed for Claude Desktop via Node.js MCP server\n" +
                    "• Plugin Version: " + BWERevitPlugin.App.GetVersion() + "\n\n" +
                    "Available Commands:\n" +
                    "• get_current_view_info\n" +
                    "• test_connection\n" +
                    "• get_available_family_types\n" +
                    "• get_selected_elements\n\n" +
                    "To use: Ask Claude Desktop questions about your Revit model!";

                ShowInfo(statusMessage, "BWE MCP Status");
                return Result.Succeeded;
            }
            catch (System.Exception ex)
            {
                HandleError(ex, "showing MCP status");
                return Result.Failed;
            }
        }
    }
}