using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BWERevitPlugin.UI;
using RevitApp = Autodesk.Revit.ApplicationServices.Application;

namespace BWERevitPlugin.Core
{
    /// <summary>
    /// Base interface for all BWE tools
    /// </summary>
    public interface IToolHandler
    {
        /// <summary>Execute the tool's main functionality</summary>
        Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements);

        /// <summary>Tool name for logging/debugging</summary>
        string ToolName { get; }
    }

    /// <summary>
    /// Base class for all BWE Revit tools with common functionality (themed UI, error handling, Revit context).
    /// Implements IExternalCommand for direct use as Revit commands.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public abstract class BaseToolHandler : IExternalCommand, IToolHandler
    {
        // Protected properties for derived classes to access Revit context
        protected UIApplication UIApp { get; private set; }
        protected RevitApp App { get; private set; }
        protected UIDocument UIDoc { get; private set; }
        protected Document Doc { get; private set; }

        public abstract string ToolName { get; }

        /// <summary>
        /// IExternalCommand implementation - entry point from Revit
        /// </summary>
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                // Store Revit context for derived classes
                UIApp = commandData.Application;
                App = UIApp.Application;
                UIDoc = UIApp.ActiveUIDocument;
                Doc = UIDoc?.Document;

                // Validate we have a document
                if (Doc == null)
                {
                    ShowWarning("No active document found. Please open a Revit document first.");
                    return Result.Cancelled;
                }

                // Call the derived class implementation
                return ExecuteInternal();
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                // User cancelled - this is normal
                return Result.Cancelled;
            }
            catch (Exception ex)
            {
                // Handle unexpected errors
                HandleError(ex, "tool execution");
                message = ex.Message;
                return Result.Failed;
            }
        }

        /// <summary>
        /// Derived classes implement this instead of Execute
        /// </summary>
        protected abstract Result ExecuteInternal();

        // ---------------------------------------------------------------------
        // Themed message helpers
        // ---------------------------------------------------------------------

        /// <summary>Common error handling for all tools (themed).</summary>
        protected void HandleError(Exception ex, string operation)
        {
            var title = $"{ToolName} Error";
            var msg = $"Error in {ToolName} during {operation}:\n\n{ex.Message}";

            // Log for debugging
            System.Diagnostics.Debug.WriteLine($"BWE Error: {msg}");
            System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");

            ThemedMessageBox.ShowError(title, msg);
        }

        /// <summary>Show success/info message to user (themed).</summary>
        protected void ShowSuccess(string message)
        {
            ThemedMessageBox.ShowInfo(ToolName, message);
        }

        /// <summary>Show info message to user (themed).</summary>
        protected void ShowInfo(string message, string title = null)
        {
            ThemedMessageBox.ShowInfo(title ?? ToolName, message);
        }

        /// <summary>Show warning message to user (themed).</summary>
        protected void ShowWarning(string message, string title = null)
        {
            ThemedMessageBox.ShowWarning(title ?? ToolName, message);
        }

        /// <summary>Show error message to user (themed).</summary>
        protected void ShowError(string message, string title = null)
        {
            ThemedMessageBox.ShowError(title ?? ToolName, message);
        }

        /// <summary>Ask a Yes/No question (themed). Returns true for Yes.</summary>
        protected bool Confirm(string message, string title = null)
        {
            return ThemedMessageBox.Confirm(title ?? ToolName, message);
        }

        // ---------------------------------------------------------------------
        // Revit-specific helper methods
        // ---------------------------------------------------------------------

        /// <summary>
        /// Execute code within a Revit transaction
        /// </summary>
        protected Result ExecuteInTransaction(string transactionName, Func<Result> action)
        {
            using (var transaction = new Transaction(Doc, transactionName))
            {
                try
                {
                    transaction.Start();
                    var result = action();

                    if (result == Result.Succeeded)
                    {
                        transaction.Commit();
                    }
                    else
                    {
                        transaction.RollBack();
                    }

                    return result;
                }
                catch (Exception ex)
                {
                    transaction.RollBack();
                    HandleError(ex, transactionName.ToLower());
                    return Result.Failed;
                }
            }
        }

        /// <summary>
        /// Execute code within a Revit transaction group (for multiple transactions)
        /// </summary>
        protected Result ExecuteInTransactionGroup(string groupName, Func<Result> action)
        {
            using (var transactionGroup = new TransactionGroup(Doc, groupName))
            {
                try
                {
                    transactionGroup.Start();
                    var result = action();

                    if (result == Result.Succeeded)
                    {
                        transactionGroup.Assimilate();
                    }
                    else
                    {
                        transactionGroup.RollBack();
                    }

                    return result;
                }
                catch (Exception ex)
                {
                    transactionGroup.RollBack();
                    HandleError(ex, groupName.ToLower());
                    return Result.Failed;
                }
            }
        }

        /// <summary>
        /// Get all elements of a specific type
        /// </summary>
        protected FilteredElementCollector GetElementsOfType<T>() where T : Element
        {
            return new FilteredElementCollector(Doc).OfClass(typeof(T));
        }

        /// <summary>
        /// Get all elements of a specific category
        /// </summary>
        protected FilteredElementCollector GetElementsOfCategory(BuiltInCategory category)
        {
            return new FilteredElementCollector(Doc).OfCategory(category);
        }

        /// <summary>
        /// Check if user has selection and optionally validate it
        /// </summary>
        protected bool HasValidSelection(Func<Element, bool> validator = null)
        {
            var selection = UIDoc.Selection;
            var elementIds = selection.GetElementIds();

            if (!elementIds.Any())
                return false;

            if (validator == null)
                return true;

            return elementIds.Select(id => Doc.GetElement(id))
                           .Where(el => el != null)
                           .Any(validator);
        }

        /// <summary>
        /// Get current user selection
        /// </summary>
        protected IList<Element> GetSelectedElements()
        {
            var selection = UIDoc.Selection;
            return selection.GetElementIds()
                          .Select(id => Doc.GetElement(id))
                          .Where(el => el != null)
                          .ToList();
        }

        /// <summary>
        /// Get current Revit view
        /// </summary>
        protected Autodesk.Revit.DB.View GetActiveView()
        {
            return Doc.ActiveView;
        }

        /// <summary>
        /// Check if the current document is a family document
        /// </summary>
        protected bool IsFamily => Doc.IsFamilyDocument;

        /// <summary>
        /// Check if the current document is a project document
        /// </summary>
        protected bool IsProject => !Doc.IsFamilyDocument;
    }
}