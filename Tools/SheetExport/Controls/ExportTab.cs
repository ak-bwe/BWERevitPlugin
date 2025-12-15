using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Autodesk.Revit.DB;
using BWERevitPlugin.UI;
using BWERevitPlugin.Tools.SheetExport.Models;
using BWERevitPlugin.Tools.SheetExport.Services;

// Namespace aliases to resolve conflicts between Revit and WinForms
using WinForms = System.Windows.Forms;
using RevitDB = Autodesk.Revit.DB;

namespace BWERevitPlugin.Tools.SheetExport.Controls
{
    /// <summary>
    /// Tab 4: Export Execution with folder selection, preview, and progress tracking
    /// FIXED: Runs export on main thread (required for Revit API)
    /// </summary>
    public class ExportTab : WinForms.UserControl
    {
        private readonly SheetExportConfig _config;
        private readonly Document _doc;
        private readonly PdfExporter _pdfExporter;
        private readonly DwgExporter _dwgExporter;

        // UI Controls
        private TableLayoutPanel _mainLayout;
        private WinForms.Panel _settingsPanel;
        private TextBox _txtExportFolder;
        private Button _btnBrowse;
        private RadioButton _rdSameFolder;
        private RadioButton _rdSplitByFormat;
        private DataGridView _gridPreview;
        private WinForms.Panel _progressPanel;
        private ProgressBar _progressBar;
        private Label _lblProgress;
        private WinForms.Panel _actionPanel;
        private Button _btnExport;
        private Button _btnCancel;
        private Button _btnOpenFolder;

        private bool _isExporting = false;
        private bool _cancelRequested = false;

        public ExportTab(SheetExportConfig config, Document doc, PdfExporter pdfExporter, DwgExporter dwgExporter)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _doc = doc ?? throw new ArgumentNullException(nameof(doc));
            _pdfExporter = pdfExporter ?? throw new ArgumentNullException(nameof(pdfExporter));
            _dwgExporter = dwgExporter ?? throw new ArgumentNullException(nameof(dwgExporter));

            InitializeComponent();
            LoadSettings();
        }

        private void InitializeComponent()
        {
            _mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 4,
                ColumnCount = 1,
                Padding = new Padding(UITheme.Metrics.OuterMargin)
            };

            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 120)); // Settings
            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // Preview grid
            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));  // Progress
            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));  // Actions

            Controls.Add(_mainLayout);

            BuildSettingsPanel();
            BuildPreviewGrid();
            BuildProgressPanel();
            BuildActionPanel();

            _mainLayout.Controls.Add(_settingsPanel, 0, 0);
            _mainLayout.Controls.Add(_gridPreview, 0, 1);
            _mainLayout.Controls.Add(_progressPanel, 0, 2);
            _mainLayout.Controls.Add(_actionPanel, 0, 3);

            UITheme.ApplyTheme(this);
        }

        private void BuildSettingsPanel()
        {
            _settingsPanel = new WinForms.Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.Colorx.Panel,
                BorderStyle = BorderStyle.FixedSingle
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 3,
                Padding = new Padding(12)
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            // Row 1: Folder selection
            var lblFolder = new Label
            {
                Text = "Export Folder:",
                AutoSize = true,
                Anchor = AnchorStyles.Left
            };

            _txtExportFolder = new TextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true
            };

            _btnBrowse = new Button
            {
                Text = "BROWSE",
                Width = 100,
                Height = UITheme.Metrics.ButtonH
            };
            UITheme.StyleButtonNeutral(_btnBrowse);
            _btnBrowse.Click += OnBrowseClick;

            // Row 2-3: Folder options
            _rdSameFolder = new RadioButton
            {
                Text = "Save all files in the same folder",
                Checked = true,
                AutoSize = true
            };

            _rdSplitByFormat = new RadioButton
            {
                Text = "Split files by format (PDF/ and DWG/ subfolders)",
                AutoSize = true
            };

            layout.Controls.Add(lblFolder, 0, 0);
            layout.Controls.Add(_txtExportFolder, 1, 0);
            layout.Controls.Add(_btnBrowse, 2, 0);
            layout.Controls.Add(_rdSameFolder, 1, 1);
            layout.SetColumnSpan(_rdSameFolder, 2);
            layout.Controls.Add(_rdSplitByFormat, 1, 2);
            layout.SetColumnSpan(_rdSplitByFormat, 2);

            _settingsPanel.Controls.Add(layout);
        }

        private void BuildPreviewGrid()
        {
            _gridPreview = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle
            };

            var colSheet = new DataGridViewTextBoxColumn
            {
                Name = "colSheet",
                HeaderText = "Sheet Number",
                Width = 120
            };

            var colName = new DataGridViewTextBoxColumn
            {
                Name = "colName",
                HeaderText = "Sheet Name",
                Width = 250
            };

            var colFormat = new DataGridViewTextBoxColumn
            {
                Name = "colFormat",
                HeaderText = "Format",
                Width = 100
            };

            var colSize = new DataGridViewTextBoxColumn
            {
                Name = "colSize",
                HeaderText = "Size",
                Width = 80
            };

            var colStatus = new DataGridViewTextBoxColumn
            {
                Name = "colStatus",
                HeaderText = "Status",
                Width = 150
            };

            var colMessage = new DataGridViewTextBoxColumn
            {
                Name = "colMessage",
                HeaderText = "Message",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            };

            _gridPreview.Columns.AddRange(new DataGridViewColumn[]
            {
                colSheet, colName, colFormat, colSize, colStatus, colMessage
            });

            UITheme.ApplyGridTheme(_gridPreview);
        }

        private void BuildProgressPanel()
        {
            _progressPanel = new WinForms.Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.Colorx.Panel,
                BorderStyle = BorderStyle.FixedSingle
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1,
                Padding = new Padding(12)
            };

            _lblProgress = new Label
            {
                Text = "Ready to export",
                Dock = DockStyle.Fill,
                Font = UITheme.Fonts.H2,
                ForeColor = UITheme.Colorx.PrimaryLime,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _progressBar = new ProgressBar
            {
                Dock = DockStyle.Fill,
                Height = 30,
                Style = ProgressBarStyle.Continuous
            };

            layout.Controls.Add(_lblProgress, 0, 0);
            layout.Controls.Add(_progressBar, 0, 1);

            _progressPanel.Controls.Add(layout);
        }

        private void BuildActionPanel()
        {
            _actionPanel = new WinForms.Panel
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
                Padding = new Padding(12, 10, 12, 10)
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _btnOpenFolder = new Button
            {
                Text = "OPEN FOLDER",
                Width = 140,
                Height = UITheme.Metrics.ButtonH,
                Enabled = false,
                Margin = new Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonAccent(_btnOpenFolder);
            _btnOpenFolder.Click += OnOpenFolderClick;

            _btnExport = new Button
            {
                Text = "START EXPORT",
                Width = 150,
                Height = UITheme.Metrics.ButtonH,
                Margin = new Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonPrimary(_btnExport);
            _btnExport.Click += OnExportClick;

            _btnCancel = new Button
            {
                Text = "CANCEL",
                Width = 120,
                Height = UITheme.Metrics.ButtonH,
                Margin = new Padding(8, 0, 0, 0),
                Enabled = false
            };
            UITheme.StyleButtonDanger(_btnCancel);
            _btnCancel.Click += OnCancelClick;

            layout.Controls.Add(new WinForms.Panel(), 0, 0);
            layout.Controls.Add(_btnOpenFolder, 1, 0);
            layout.Controls.Add(_btnExport, 2, 0);
            layout.Controls.Add(_btnCancel, 3, 0);

            _actionPanel.Controls.Add(layout);
        }

        private void LoadSettings()
        {
            // Set default export folder to user's Documents
            var documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            _txtExportFolder.Text = Path.Combine(documentsPath, "Revit Exports");
            _config.ExportFolder = _txtExportFolder.Text;

            RefreshPreview();
        }

        private void RefreshPreview()
        {
            _gridPreview.Rows.Clear();

            var selectedSheets = _config.SelectedSheets;
            if (!selectedSheets.Any())
            {
                _lblProgress.Text = "No sheets selected for export";
                return;
            }

            foreach (var sheet in selectedSheets)
            {
                var format = GetFormatString();

                var row = new DataGridViewRow();
                row.CreateCells(_gridPreview);
                row.Tag = sheet;

                row.Cells[0].Value = sheet.SheetNumber;
                row.Cells[1].Value = sheet.SheetName;
                row.Cells[2].Value = format;
                row.Cells[3].Value = sheet.Size;
                row.Cells[4].Value = "Pending";
                row.Cells[5].Value = "";

                _gridPreview.Rows.Add(row);
            }

            _lblProgress.Text = $"Ready to export {selectedSheets.Count} sheets";
            _progressBar.Value = 0;
            _progressBar.Maximum = selectedSheets.Count;
        }

        private string GetFormatString()
        {
            if (_config.ExportPdf && _config.ExportDwg)
                return "PDF + DWG";
            else if (_config.ExportPdf)
                return "PDF";
            else if (_config.ExportDwg)
                return "DWG";
            else
                return "None";
        }

        private void OnBrowseClick(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select export folder";
                dialog.SelectedPath = _txtExportFolder.Text;

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    _txtExportFolder.Text = dialog.SelectedPath;
                    _config.ExportFolder = dialog.SelectedPath;
                }
            }
        }

        private void OnExportClick(object sender, EventArgs e)
        {
            if (_isExporting)
                return;

            // Validate configuration
            var validation = _config.Validate();
            if (!validation.isValid)
            {
                ThemedMessageBox.ShowError("Export Validation", validation.errorMessage);
                return;
            }

            // Check for duplicates
            var duplicates = _config.GetDuplicateFileNames();
            if (duplicates.Any())
            {
                var msg = $"Duplicate filenames detected:\n\n{string.Join("\n", duplicates)}\n\n" +
                         "Continue with export? Duplicate files will overwrite each other.";
                if (!ThemedMessageBox.Confirm("Duplicate Filenames", msg))
                    return;
            }

            // Start export
            StartExport();
        }

        private void StartExport()
        {
            _isExporting = true;
            _cancelRequested = false;
            _btnExport.Enabled = false;
            _btnCancel.Enabled = true;
            _btnOpenFolder.Enabled = false;

            // Initialize logger
            DebugLogger.Initialize("SheetExport");
            DebugLogger.LogExportStart(_config.SelectedSheets.Count, _config.ExportPdf, _config.ExportDwg);
            DebugLogger.LogConfiguration(_config.ExportFolder, _config.NamingRule.GetDisplayString());

            // Save folder settings
            _config.SaveInSameFolder = _rdSameFolder.Checked;
            _config.EnsureExportFoldersExist();

            // Reset status
            _config.ResetExportStatus();
            _config.StartExport();

            // Run export synchronously on main thread (required for Revit API)
            // Use Application.DoEvents() to keep UI responsive
            var sheets = _config.SelectedSheets;

            for (int i = 0; i < sheets.Count; i++)
            {
                if (_cancelRequested)
                    break;

                var sheet = sheets[i];

                // Update UI
                _lblProgress.Text = $"Exporting {i + 1} of {sheets.Count}: {sheet.SheetNumber}";
                _progressBar.Value = i;
                UpdateGridRow(sheet, ExportStatus.Exporting, "Exporting...");
                Application.DoEvents();

                sheet.MarkExporting();

                bool pdfSuccess = true;
                bool dwgSuccess = true;

                try
                {
                    // PDF Export
                    if (_config.ExportPdf)
                    {
                        var pdfFolder = _config.GetPdfFolder();
                        var pdfPath = Path.Combine(pdfFolder, sheet.GeneratedFileName + ".pdf");
                        pdfSuccess = _pdfExporter.ExportSheet(sheet, _config.PdfSettings, pdfPath);
                    }

                    // DWG Export
                    if (_config.ExportDwg)
                    {
                        var dwgFolder = _config.GetDwgFolder();
                        var dwgPath = Path.Combine(dwgFolder, sheet.GeneratedFileName + ".dwg");
                        dwgSuccess = _dwgExporter.ExportSheet(sheet, _config.DwgSettings, dwgPath);
                    }

                    // Update status
                    if (pdfSuccess && dwgSuccess)
                    {
                        sheet.MarkSuccess("Exported successfully");
                        UpdateGridRow(sheet, ExportStatus.Success, "Exported successfully");
                    }
                    else
                    {
                        var failedFormats = new List<string>();
                        if (!pdfSuccess) failedFormats.Add("PDF");
                        if (!dwgSuccess) failedFormats.Add("DWG");
                        var msg = $"Failed: {string.Join(", ", failedFormats)}";
                        sheet.MarkFailed(msg);
                        UpdateGridRow(sheet, ExportStatus.Failed, msg);
                    }
                }
                catch (Exception ex)
                {
                    sheet.MarkFailed(ex.Message);
                    UpdateGridRow(sheet, ExportStatus.Failed, ex.Message);
                    DebugLogger.Error($"Export failed for {sheet.SheetNumber}", ex);
                }

                _config.UpdateStatistics(sheet);
                Application.DoEvents();
            }

            // Complete export
            ExportCompleted();
        }

        private void UpdateGridRow(SheetInfo sheet, ExportStatus status, string message)
        {
            foreach (DataGridViewRow row in _gridPreview.Rows)
            {
                if (row.Tag == sheet)
                {
                    row.Cells[4].Value = status.ToString();
                    row.Cells[5].Value = message;

                    // Color code status
                    switch (status)
                    {
                        case ExportStatus.Success:
                            row.DefaultCellStyle.ForeColor = UITheme.Colorx.Success;
                            break;
                        case ExportStatus.Failed:
                            row.DefaultCellStyle.ForeColor = UITheme.Colorx.Error;
                            break;
                        case ExportStatus.Exporting:
                            row.DefaultCellStyle.ForeColor = UITheme.Colorx.Info;
                            break;
                        default:
                            row.DefaultCellStyle.ForeColor = UITheme.Colorx.Text;
                            break;
                    }
                    break;
                }
            }
        }

        private void ExportCompleted()
        {
            _isExporting = false;
            _config.CompleteExport();

            var duration = _config.GetExportDuration() ?? TimeSpan.Zero;
            DebugLogger.LogExportComplete(_config.SuccessCount, _config.FailedCount,
                _config.SelectedSheets.Count, duration);

            _lblProgress.Text = _config.GetExportSummary();
            _progressBar.Value = _progressBar.Maximum;

            _btnExport.Enabled = true;
            _btnCancel.Enabled = false;
            _btnOpenFolder.Enabled = true;

            // Show summary
            var summary = _config.GetExportSummary();
            ThemedMessageBox.ShowInfo("Export Complete", summary);

            // Cleanup old logs
            DebugLogger.CleanupOldLogs();
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            if (ThemedMessageBox.Confirm("Cancel Export", "Are you sure you want to cancel the export?"))
            {
                _cancelRequested = true;
                _lblProgress.Text = "Cancelling...";
            }
        }

        private void OnOpenFolderClick(object sender, EventArgs e)
        {
            try
            {
                if (Directory.Exists(_config.ExportFolder))
                {
                    System.Diagnostics.Process.Start("explorer.exe", _config.ExportFolder);
                }
            }
            catch (Exception ex)
            {
                ThemedMessageBox.ShowError("Error", $"Failed to open folder: {ex.Message}");
            }
        }

        public void OnTabEnter()
        {
            RefreshPreview();
        }
    }
}