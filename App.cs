using System;
using System.Reflection;
using System.Windows.Media.Imaging;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using BWERevitPlugin.Tools.About;
using BWERevitPlugin.Core; // Add this for RevitMCPServer
using System.Threading.Tasks;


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

        // MCP Server instance
        private RevitMCPServer _mcpServer;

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

                // Initialize MCP Server
                InitializeMCPServer(application);

                // Log successful startup
                System.Diagnostics.Debug.WriteLine("BWE Revit Plugin loaded successfully with MCP support");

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
                // Stop MCP Server
                _mcpServer?.Stop();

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
        /// Initialize the MCP Server for Claude Desktop communication
        /// </summary>
        private void InitializeMCPServer(UIControlledApplication application)
        {
            try
            {
                // We need to wait for Revit to be fully loaded before starting the server
                application.Idling += OnRevitIdling;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"MCP Server initialization error: {ex.Message}");
                TaskDialog.Show("BWE MCP Error",
                    $"Failed to initialize MCP server: {ex.Message}\n\nBWE plugin will continue without MCP support.");
            }
        }

        /// <summary>
        /// Start MCP server once Revit is fully loaded
        /// </summary>
        private void OnRevitIdling(object sender, Autodesk.Revit.UI.Events.IdlingEventArgs e)
        {
            // Remove the event handler so this only runs once
            UIControlledApp.Idling -= OnRevitIdling;

            try
            {
                // We'll pass null for now and modify RevitMCPServer to handle this
                _mcpServer = new RevitMCPServer(null);
                _mcpServer.LogMessage += OnMCPLogMessage;

                // Start the server in background
                _ = Task.Run(async () => await _mcpServer.StartAsync());

                System.Diagnostics.Debug.WriteLine("BWE MCP Server started successfully");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error starting MCP server: {ex.Message}");
            }
        }

        /// <summary>
        /// Handle MCP server log messages
        /// </summary>
        private void OnMCPLogMessage(object sender, string message)
        {
            System.Diagnostics.Debug.WriteLine($"BWE MCP: {message}");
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

            // Create panels
            CreateInfoPanel(application, tabName);

            // Add MCP status panel
            CreateMCPPanel(application, tabName);

            System.Diagnostics.Debug.WriteLine($"Created ribbon interface for '{tabName}'");
        }

        /// <summary>
        /// Create the Info panel with About button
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
        /// Create MCP status panel
        /// </summary>
        private void CreateMCPPanel(UIControlledApplication application, string tabName)
        {
            try
            {
                RibbonPanel panel = application.CreateRibbonPanel(tabName, "MCP");

                var mcpButton = CreatePushButton(
                    panel,
                    "MCPStatusCommand",
                    "MCP Status",
                    "BWERevitPlugin.Core.MCPStatusCommand",
                    "Check MCP server status for Claude Desktop integration"
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Could not create MCP panel: {ex.Message}");
            }
        }

        /// <summary>
        /// Helper method to create push buttons with consistent styling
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