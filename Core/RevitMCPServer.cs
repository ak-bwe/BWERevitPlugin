using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Reflection;

namespace BWERevitPlugin.Core
{
    /// <summary>
    /// MCP Socket Server for BWE Revit Plugin - handles communication with Node.js MCP server
    /// </summary>
    public class RevitMCPServer
    {
        private TcpListener _listener;
        private bool _isRunning;
        private const int Port = 8080;
        private UIApplication _uiApp;

        public event EventHandler<string> LogMessage;

        public RevitMCPServer(UIApplication uiApp)
        {
            _uiApp = uiApp;
        }

        public async Task StartAsync()
        {
            try
            {
                _listener = new TcpListener(IPAddress.Loopback, Port);
                _listener.Start();
                _isRunning = true;

                LogMessage?.Invoke(this, $"BWE MCP Server started on port {Port}");

                while (_isRunning)
                {
                    var tcpClient = await _listener.AcceptTcpClientAsync();
                    _ = Task.Run(() => HandleClientAsync(tcpClient));
                }
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"MCP Server error: {ex.Message}");
            }
        }

        public void Stop()
        {
            _isRunning = false;
            _listener?.Stop();
            LogMessage?.Invoke(this, "MCP Server stopped");
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            try
            {
                using (client)
                {
                    var stream = client.GetStream();
                    var buffer = new byte[8192];

                    while (client.Connected && _isRunning)
                    {
                        var bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                        if (bytesRead == 0) break;

                        var message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                        LogMessage?.Invoke(this, $"Received: {message.Substring(0, Math.Min(100, message.Length))}...");

                        var response = await ProcessMessageAsync(message);

                        var responseBytes = Encoding.UTF8.GetBytes(response);
                        await stream.WriteAsync(responseBytes, 0, responseBytes.Length);
                        await stream.FlushAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"Client handler error: {ex.Message}");
            }
        }

        private async Task<string> ProcessMessageAsync(string message)
        {
            try
            {
                var request = JObject.Parse(message);
                var method = request["method"]?.ToString();
                var parameters = request["params"] as JObject ?? new JObject();
                var id = request["id"];

                LogMessage?.Invoke(this, $"Processing command: {method}");

                var result = await ExecuteCommandAsync(method, parameters);

                var response = new JObject
                {
                    ["jsonrpc"] = "2.0",
                    ["result"] = result,
                    ["id"] = id
                };

                return response.ToString();
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"Message processing error: {ex.Message}");

                var errorResponse = new JObject
                {
                    ["jsonrpc"] = "2.0",
                    ["error"] = new JObject
                    {
                        ["code"] = -32603,
                        ["message"] = "Internal error",
                        ["data"] = ex.Message
                    },
                    ["id"] = null
                };

                return errorResponse.ToString();
            }
        }

        private async Task<JToken> ExecuteCommandAsync(string method, JObject parameters)
        {
            // For now, execute directly - we'll handle thread safety later if needed
            return await Task.Run(() =>
            {
                try
                {
                    return ExecuteRevitCommand(method, parameters);
                }
                catch (Exception ex)
                {
                    throw new Exception($"Command execution failed: {ex.Message}");
                }
            });
        }

        private JToken ExecuteRevitCommand(string method, JObject parameters)
        {
            // Declare variables at method level so they're available throughout
            Document doc = null;
            UIDocument uidoc = null;

            try
            {
                // Get current document through a more reliable method
                if (_uiApp == null)
                {
                    // Get UIApplication through reflection from UIControlledApplication
                    var controlledApp = BWERevitPlugin.App.UIControlledApp;
                    if (controlledApp != null)
                    {
                        var field = typeof(UIControlledApplication).GetField("m_application",
                            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        var revitApp = field?.GetValue(controlledApp) as Autodesk.Revit.ApplicationServices.Application;

                        if (revitApp != null)
                        {
                            _uiApp = new UIApplication(revitApp);
                        }
                    }
                }

                // Get the active document
                if (_uiApp != null)
                {
                    uidoc = _uiApp.ActiveUIDocument;
                    doc = uidoc?.Document;
                }

                LogMessage?.Invoke(this, $"Document access: UIApp={_uiApp != null}, UIDoc={uidoc != null}, Doc={doc != null}");
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"Error accessing document: {ex.Message}");
            }

            switch (method)
            {
                case "get_current_view_info":
                    return GetCurrentViewInfo(doc);

                case "test_connection":
                    return JObject.FromObject(new
                    {
                        status = "success",
                        message = "BWE Revit Plugin MCP connection working",
                        timestamp = DateTime.Now,
                        revitVersion = _uiApp?.Application?.VersionName ?? "Unknown",
                        pluginVersion = App.GetVersion()
                    });

                case "get_available_family_types":
                    return GetAvailableFamilyTypes(doc, parameters);

                case "get_selected_elements":
                    return GetSelectedElements(uidoc);

                default:
                    throw new NotImplementedException($"Command '{method}' not implemented yet");
            }
        }

        private JToken GetCurrentViewInfo(Document doc)
        {
            if (doc == null)
                return JObject.FromObject(new { error = "No active document" });

            var activeView = doc.ActiveView;
            if (activeView == null)
                return JObject.FromObject(new { error = "No active view" });

            return JObject.FromObject(new
            {
                viewName = activeView.Name,
                viewType = activeView.ViewType.ToString(),
                viewId = activeView.Id.Value,
                scale = activeView.Scale,
                detailLevel = activeView.DetailLevel.ToString(),
                cropBoxActive = activeView.CropBoxActive,
                projectName = doc.Title,
                documentPath = doc.PathName
            });
        }

        private JToken GetAvailableFamilyTypes(Document doc, JObject parameters)
        {
            if (doc == null)
                return JObject.FromObject(new { error = "No active document" });

            var familyTypes = new List<object>();
            var collector = new FilteredElementCollector(doc)
                .OfClass(typeof(FamilySymbol));

            foreach (FamilySymbol familySymbol in collector)
            {
                familyTypes.Add(new
                {
                    id = familySymbol.Id.Value,
                    name = familySymbol.Name,
                    familyName = familySymbol.Family.Name,
                    categoryName = familySymbol.Category?.Name
                });
            }

            return JObject.FromObject(new
            {
                familyTypes = familyTypes.Take(100).ToArray(), // Limit to first 100
                totalCount = familyTypes.Count
            });
        }

        private JToken GetSelectedElements(UIDocument uidoc)
        {
            if (uidoc == null)
                return JObject.FromObject(new { error = "No active UI document" });

            var selection = uidoc.Selection.GetElementIds();
            var elements = new List<object>();

            foreach (var elementId in selection)
            {
                var element = uidoc.Document.GetElement(elementId);
                if (element != null)
                {
                    elements.Add(new
                    {
                        id = element.Id.Value,
                        name = element.Name,
                        category = element.Category?.Name,
                        elementType = element.GetType().Name
                    });
                }
            }

            return JObject.FromObject(new
            {
                selectedElements = elements,
                count = elements.Count
            });
        }
    }
}