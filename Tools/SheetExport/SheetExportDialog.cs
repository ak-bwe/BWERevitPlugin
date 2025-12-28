using Autodesk.Revit.DB;
using BWERevitPlugin.Tools.SheetExport.Controls;
using BWERevitPlugin.Tools.SheetExport.Models;
using BWERevitPlugin.Tools.SheetExport.Services;
using BWERevitPlugin.UI;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using RevitDB = Autodesk.Revit.DB;
// Namespace aliases to resolve conflicts between Revit and WinForms
using WinForms = System.Windows.Forms;

namespace BWERevitPlugin.Tools.SheetExport
{
    /// <summary>
    /// Main dialog for BWE Sheet Export Tool - integrates all 4 tabs
    /// Now supports NamingPopup triggered from SelectionTab column header
    /// </summary>
    public sealed class SheetExportDialog : WinForms.Form
    {
        private readonly Document _doc;
        private readonly SheetExportConfig _config;

        // Services
        private readonly SheetCollector _sheetCollector;
        private readonly ParameterService _paramService;
        private readonly NamingEngine _namingEngine;
        private readonly PdfExporter _pdfExporter;
        private readonly DwgExporter _dwgExporter;

        // UI Controls
        private TabControl _tabControl;
        private SelectionTab _selectionTab;
        private NamingTab _namingTab;
        private FormatTab _formatTab;
        private ExportTab _exportTab;

        private WinForms.Panel _buttonPanel;
        private Button _btnNext;
        private Button _btnBack;
        private Button _btnClose;

        public SheetExportDialog(Document doc)
        {
            _doc = doc ?? throw new ArgumentNullException(nameof(doc));
            _config = new SheetExportConfig();

            // Initialize services
            _sheetCollector = new SheetCollector(_doc);
            _paramService = new ParameterService(_doc);
            _namingEngine = new NamingEngine();
            _pdfExporter = new PdfExporter(_doc);
            _dwgExporter = new DwgExporter(_doc);

            UITheme.SetupForm(this, "BWE Sheet Export Tool", new Size(1600, 1000));

            BuildUI();
            WireEvents();
        }

        private void BuildUI()
        {
            // Main layout
            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1
            };

            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Tab content
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70)); // Button panel

            Controls.Add(mainLayout);

            // Tab control
            _tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = UITheme.Fonts.H2
            };

            // Create tabs
            var tab1 = new TabPage("1. Selection");
            var tab2 = new TabPage("2. Naming");
            var tab3 = new TabPage("3. Format");
            var tab4 = new TabPage("4. Export");

            // Create tab controls
            _selectionTab = new SelectionTab(_config, _sheetCollector)
            {
                Dock = DockStyle.Fill
            };

            _namingTab = new NamingTab(_config, _paramService, _namingEngine, _sheetCollector)
            {
                Dock = DockStyle.Fill
            };
            _namingTab.SetSelectionTabReference(_selectionTab);

            _formatTab = new FormatTab(_config)
            {
                Dock = DockStyle.Fill
            };

            _exportTab = new ExportTab(_config, _doc, _pdfExporter, _dwgExporter)
            {
                Dock = DockStyle.Fill
            };

            // Add controls to tabs
            tab1.Controls.Add(_selectionTab);
            tab2.Controls.Add(_namingTab);
            tab3.Controls.Add(_formatTab);
            tab4.Controls.Add(_exportTab);

            _tabControl.TabPages.Add(tab1);
            _tabControl.TabPages.Add(tab2);
            _tabControl.TabPages.Add(tab3);
            _tabControl.TabPages.Add(tab4);

            // Button panel
            BuildButtonPanel();

            mainLayout.Controls.Add(_tabControl, 0, 0);
            mainLayout.Controls.Add(_buttonPanel, 0, 1);

            UITheme.Apply(this);
        }

        private void BuildButtonPanel()
        {
            _buttonPanel = new WinForms.Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.Colorx.Panel,
                BorderStyle = BorderStyle.FixedSingle
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 1,
                ColumnCount = 4,
                Padding = new Padding(UITheme.Metrics.OuterMargin, 10, UITheme.Metrics.OuterMargin, 10)
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); // Spacer
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));     // Back
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));     // Next
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));     // Close

            _btnBack = new Button
            {
                Text = "← BACK",
                Width = 120,
                Height = UITheme.Metrics.ButtonH,
                Margin = new Padding(8, 0, 0, 0),
                Enabled = false
            };
            UITheme.StyleButtonNeutral(_btnBack);

            _btnNext = new Button
            {
                Text = "NEXT →",
                Width = 120,
                Height = UITheme.Metrics.ButtonH,
                Margin = new Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonPrimary(_btnNext);

            _btnClose = new Button
            {
                Text = "CLOSE",
                Width = 120,
                Height = UITheme.Metrics.ButtonH,
                Margin = new Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonDanger(_btnClose);

            layout.Controls.Add(new WinForms.Panel(), 0, 0); // Spacer
            layout.Controls.Add(_btnBack, 1, 0);
            layout.Controls.Add(_btnNext, 2, 0);
            layout.Controls.Add(_btnClose, 3, 0);

            _buttonPanel.Controls.Add(layout);
        }

        private void WireEvents()
        {
            _tabControl.SelectedIndexChanged += OnTabChanged;
            _btnBack.Click += OnBackClick;
            _btnNext.Click += OnNextClick;
            _btnClose.Click += OnCloseClick;

            // Wire up the Custom File Name header click to open naming popup
            _selectionTab.CustomFileNameHeaderClicked += OnCustomFileNameHeaderClicked;

            Load += OnFormLoad;
        }

        private void OnFormLoad(object sender, EventArgs e)
        {
            UpdateNavigationButtons();
        }

        /// <summary>
        /// Handle click on Custom File Name column header - opens NamingPopup
        /// </summary>
        private void OnCustomFileNameHeaderClicked(object sender, EventArgs e)
        {
            using (var popup = new NamingPopup(_config, _paramService, _namingEngine, _sheetCollector))
            {
                // Wire up live preview updates (optional - updates while popup is open)
                popup.NamingChanged += (s, args) =>
                {
                    // Update the preview column in real-time as user configures naming
                    _selectionTab.RefreshCustomFileNames();
                };

                var result = popup.ShowDialog(this);

                if (result == DialogResult.OK)
                {
                    // Ensure file names are generated and preview is updated
                    _config.GenerateFileNames();
                    _selectionTab.RefreshCustomFileNames();
                }
                else
                {
                    // User cancelled - still refresh in case they made changes before cancelling
                    // (NamingPopup modifies _config directly, so changes persist even on cancel)
                    _config.GenerateFileNames();
                    _selectionTab.RefreshCustomFileNames();
                }
            }
        }

        private void OnTabChanged(object sender, EventArgs e)
        {
            UpdateNavigationButtons();

            // Trigger tab-specific actions
            switch (_tabControl.SelectedIndex)
            {
                case 3: // Export tab
                    _exportTab.OnTabEnter();
                    break;
            }
        }

        private void UpdateNavigationButtons()
        {
            var currentTab = _tabControl.SelectedIndex;
            var totalTabs = _tabControl.TabPages.Count;

            // Back button
            _btnBack.Enabled = currentTab > 0;

            // Next button
            if (currentTab < totalTabs - 1)
            {
                _btnNext.Text = "NEXT →";
                _btnNext.Enabled = true;
            }
            else
            {
                _btnNext.Text = "FINISHED";
                _btnNext.Enabled = false; // Last tab, no next
            }
        }

        private void OnBackClick(object sender, EventArgs e)
        {
            if (_tabControl.SelectedIndex > 0)
            {
                _tabControl.SelectedIndex--;
            }
        }

        private void OnNextClick(object sender, EventArgs e)
        {
            // Validate current tab before moving forward
            if (!ValidateCurrentTab())
                return;

            if (_tabControl.SelectedIndex < _tabControl.TabPages.Count - 1)
            {
                _tabControl.SelectedIndex++;
            }
        }

        private bool ValidateCurrentTab()
        {
            switch (_tabControl.SelectedIndex)
            {
                case 0: // Selection tab
                    if (_config.SelectedSheets.Count == 0)
                    {
                        ThemedMessageBox.ShowWarning("No Sheets Selected",
                            "Please select at least one sheet to export.");
                        return false;
                    }
                    break;

                case 1: // Naming tab
                    var namingValidation = _config.NamingRule.Validate();
                    if (!namingValidation.isValid)
                    {
                        ThemedMessageBox.ShowWarning("Naming Rule Invalid",
                            namingValidation.errorMessage);
                        return false;
                    }

                    // Check for duplicates
                    _config.GenerateFileNames();
                    var duplicates = _config.GetDuplicateFileNames();
                    if (duplicates.Count > 0)
                    {
                        var msg = $"Warning: {duplicates.Count} duplicate filename(s) detected:\n\n" +
                                 string.Join("\n", duplicates.Take(5));
                        if (duplicates.Count > 5)
                            msg += $"\n... and {duplicates.Count - 5} more";

                        msg += "\n\nDuplicates will overwrite each other. Continue anyway?";

                        if (!ThemedMessageBox.Confirm("Duplicate Filenames", msg))
                            return false;
                    }
                    break;

                case 2: // Format tab
                    // Save format settings before moving to export
                    _formatTab.SaveSettings();

                    if (!_config.ExportPdf && !_config.ExportDwg)
                    {
                        ThemedMessageBox.ShowWarning("No Format Selected",
                            "Please select at least one export format (PDF or DWG).");
                        return false;
                    }
                    break;
            }

            return true;
        }

        private void OnCloseClick(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Confirm close if on export tab and export is in progress
            // (This would need additional state tracking in ExportTab)

            base.OnFormClosing(e);
        }
    }
}