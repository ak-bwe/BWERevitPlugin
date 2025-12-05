using System;
using System.Reflection;
using System.Windows.Media.Imaging;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using BWERevitPlugin.Tools.About;

#if EXPIRATION_ENABLED
using BWERevitPlugin.Core.Security;
#endif

namespace BWERevitPlugin
{
    /// <summary>
    /// Main application class for BWE Revit Plugin
    /// Implements IExternalApplication for Revit plugin lifecycle management
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class App : IExternalApplication
    {
        // Static reference to the application for other classes to use
        public static App Instance { get; private set; }
        public static UIControlledApplication UIControlledApp { get; private set; }

        /// <summary>
        /// Called when Revit starts up - initialize the plugin
        /// </summary>
        public Result OnStartup(UIControlledApplication application)
        {
            try
            {
                // Store references
                Instance = this;
                UIControlledApp = application;

#if EXPIRATION_ENABLED
                // Security check - only active when expiration is enabled
                if (!BWERevitPlugin.Core.Security.ExpirationManager.IsPluginValid())
                {
                    return Result.Failed; // Block startup if expired
                }
#endif

                // Create the ribbon tab and panel
                CreateRibbonInterface(application);

                // Log successful startup
                System.Diagnostics.Debug.WriteLine("BWE Revit Plugin loaded successfully");

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                // Log error and show user-friendly message
                System.Diagnostics.Debug.WriteLine($"BWE Plugin startup error: {ex.Message}");

                TaskDialog.Show("BWE Plugin Error",
                    $"Failed to load BWE Automation Tools:\n\n{ex.Message}\n\nContact IT support if this persists.");

                return Result.Failed;
            }
        }

        /// <summary>
        /// Called when Revit shuts down - cleanup resources
        /// </summary>
        public Result OnShutdown(UIControlledApplication application)
        {
            try
            {
                // Cleanup if needed
                System.Diagnostics.Debug.WriteLine("BWE Revit Plugin shutting down");
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"BWE Plugin shutdown error: {ex.Message}");
                return Result.Failed;
            }
        }

        /// <summary>
        /// Create the BWE ribbon tab and populate it with tools
        /// </summary>
        private void CreateRibbonInterface(UIControlledApplication application)
        {
            // Create the main tab
            const string tabName = "BWE Automation Tools";

            try
            {
                application.CreateRibbonTab(tabName);
            }
            catch (Autodesk.Revit.Exceptions.ArgumentException)
            {
                // Tab already exists - this is fine during development
                System.Diagnostics.Debug.WriteLine($"Tab '{tabName}' already exists");
            }

            // Create panels - developers will add their tools here following the pattern
            CreateInfoPanel(application, tabName);
            CreateQualityControlPanel(application, tabName);
            CreateProductivityPanel(application, tabName);

            // TODO: Add more panels as needed for different tool categories
            // Example: CreateModelAnalysisPanel(application, tabName);
            // Example: CreateParameterToolsPanel(application, tabName);

            System.Diagnostics.Debug.WriteLine($"Created ribbon interface for '{tabName}'");
        }

        /// <summary>
        /// Create the Info panel with About button
        /// This is the standard panel that should always exist
        /// </summary>
        private void CreateInfoPanel(UIControlledApplication application, string tabName)
        {
            // Create panel
            RibbonPanel panel = application.CreateRibbonPanel(tabName, "Info");

            // Create About button
            var aboutButton = CreatePushButton(
                panel,
                "AboutCommand",
                "About",
                "BWERevitPlugin.Tools.About.AboutCommand",
                "Learn about BWE Automation Tools",
                "About_32.png",
                "About_16.png"
            );

            // Set as large button
            aboutButton.LargeImage = GetEmbeddedImage("About_32.png");
            aboutButton.Image = GetEmbeddedImage("About_16.png");
        }

        /// <summary>
        /// Create the Quality Control panel with Smart Isolation tool
        /// </summary>
        private void CreateQualityControlPanel(UIControlledApplication application, string tabName)
        {
            // Create panel
            RibbonPanel panel = application.CreateRibbonPanel(tabName, "Quality Control");

            // Create Smart Isolation button
            var smartIsolationButton = CreatePushButton(
                panel,
                "SmartIsolationCommand",
                "Smart\nIsolation",
                "BWERevitPlugin.Tools.QualityControl.SmartIsolationCommand",
                "Filter and isolate elements by category, parameter, and values with multiple conditions",
                "SmartIsolation_32.png",
                "SmartIsolation_16.png"
            );

            // Set as large button for better visibility
            smartIsolationButton.LargeImage = GetEmbeddedImage("SmartIsolation_32.png");
            smartIsolationButton.Image = GetEmbeddedImage("SmartIsolation_16.png");

            // TODO: Add more Quality Control tools here following the same pattern
            // Example:
            // var modelCheckerButton = CreatePushButton(
            //     panel,
            //     "ModelCheckerCommand", 
            //     "Model\nChecker",
            //     "BWERevitPlugin.Tools.QualityControl.ModelCheckerCommand",
            //     "Check model for common issues and standards compliance",
            //     "ModelChecker_32.png",
            //     "ModelChecker_16.png"
            // );
        }

        /// <summary>
        /// Create the Productivity panel with Sheet Export tool
        /// </summary>
        private void CreateProductivityPanel(UIControlledApplication application, string tabName)
        {
            // Create panel
            RibbonPanel panel = application.CreateRibbonPanel(tabName, "Productivity");

            // Create Sheet Export button
            var sheetExportButton = CreatePushButton(
                panel,
                "SheetExportCommand",
                "Sheet\nExport",
                "BWERevitPlugin.Tools.SheetExport.SheetExportCommand",
                "Export sheets to PDF and DWG with advanced naming conventions and batch processing",
                "SheetExport_32.png",
                "SheetExport_16.png"
            );

            // Set as large button for better visibility
            sheetExportButton.LargeImage = GetEmbeddedImage("SheetExport_32.png");
            sheetExportButton.Image = GetEmbeddedImage("SheetExport_16.png");

            // TODO: Add more Productivity tools here following the same pattern
            // Example:
            // var viewTemplateButton = CreatePushButton(
            //     panel,
            //     "ViewTemplateCommand",
            //     "View\nTemplates",
            //     "BWERevitPlugin.Tools.Productivity.ViewTemplateCommand",
            //     "Manage and apply view templates across multiple views",
            //     "ViewTemplate_32.png",
            //     "ViewTemplate_16.png"
            // );
        }

        /// <summary>
        /// Helper method to create push buttons with consistent styling
        /// Use this method when adding new tools to maintain consistency
        /// </summary>
        private PushButton CreatePushButton(
            RibbonPanel panel,
            string commandName,
            string buttonText,
            string className,
            string tooltip,
            string largeImageName = null,
            string smallImageName = null)
        {
            // Create button data
            var buttonData = new PushButtonData(
                commandName,
                buttonText,
                Assembly.GetExecutingAssembly().Location,
                className)
            {
                ToolTip = tooltip
            };

            // Create the button
            var button = panel.AddItem(buttonData) as PushButton;

            // Set images if provided
            if (!string.IsNullOrEmpty(largeImageName))
            {
                button.LargeImage = GetEmbeddedImage(largeImageName);
            }

            if (!string.IsNullOrEmpty(smallImageName))
            {
                button.Image = GetEmbeddedImage(smallImageName);
            }

            return button;
        }

        /// <summary>
        /// Load image from embedded resources or file system
        /// </summary>
        private BitmapImage GetEmbeddedImage(string imageName)
        {
            try
            {
                // First try to load from Images folder next to the DLL
                string assemblyLocation = Assembly.GetExecutingAssembly().Location;
                string assemblyFolder = System.IO.Path.GetDirectoryName(assemblyLocation);
                string imagePath = System.IO.Path.Combine(assemblyFolder, "Images", imageName);

                if (System.IO.File.Exists(imagePath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(imagePath);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    return bitmap;
                }

                // If file doesn't exist, we could create a default image or return null
                System.Diagnostics.Debug.WriteLine($"Image not found: {imagePath}");
                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading image {imageName}: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Get the version of the plugin
        /// </summary>
        public static string GetVersion()
        {
            try
            {
                var version = Assembly.GetExecutingAssembly().GetName().Version;
                return $"{version.Major}.{version.Minor}.{version.Build}";
            }
            catch
            {
                return "1.0.0";
            }
        }

        /// <summary>
        /// Get the plugin installation path
        /// </summary>
        public static string GetPluginPath()
        {
            try
            {
                return System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}