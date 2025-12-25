using System;
using System.Collections.Generic;
using System.ComponentModel;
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
    /// Tab 4: Export Execution with folder selection, preview, progress tracking,
    /// retry failed sheets, and combine PDF option.
    /// Note: Revit API requires main thread execution, but UI is kept responsive
    /// through efficient message pumping and incremental updates.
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
        private CheckBox _chkCombinePdf;
        private TextBox _txtCombinedFileName;
        private DataGridView _gridPreview;
        private WinForms.Panel _progressPanel;
        private ProgressBar _progressBar;
        private Label _lblProgress;
        private Label _lblElapsedTime;
        private WinForms.Panel _actionPanel;
        private Button _btnExport;
        private Button _btnRetryFailed;
        private Button _btnCancel;
        private Button _btnOpenFolder;

        // Export state
        private bool _isExporting = false;
        private bool _cancelRequested = false;
        private List<SheetInfo> _failedSheets = new List<SheetInfo>();
        private DateTime _exportStartTime;
        private System.Windows.Forms.Timer _elapsedTimer;

        public ExportTab(SheetExportConfig config, Document doc, PdfExporter pdfExporter, DwgExporter dwgExporter)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _doc = doc ?? throw new ArgumentNullException(nameof(doc));
            _pdfExporter = pdfExporter ?? throw new ArgumentNullException(nameof(pdfExporter));
            _dwgExporter = dwgExporter ?? throw new ArgumentNullException(nameof(dwgExporter));

            InitializeComponent();
            LoadSettings();
            SetupElapsedTimer();
        }

        private void SetupElapsedTimer()
        {
            _elapsedTimer = new System.Windows.Forms.Timer();
            _elapsedTimer.Interval = 1000; // Update every second
            _elapsedTimer.Tick += (s, e) =>
            {
                if (_isExporting)
                {
                    var elapsed = DateTime.Now - _exportStartTime;
                    _lblElapsedTime.Text = $"Elapsed: {elapsed:mm\\:ss}";
                }
            };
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

            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 160)); // Settings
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
                RowCount = 5,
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

            // Row 4-5: Combine PDF option
            _chkCombinePdf = new CheckBox
            {
                Text = "Combine all sheets into single PDF",
                AutoSize = true,
                Checked = false
            };
            _chkCombinePdf.CheckedChanged += OnCombinePdfChanged;

            var combinePanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                WrapContents = false
            };

            var lblCombinedName = new Label
            {
                Text = "Combined PDF name:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(20, 5, 5, 0)
            };

            _txtCombinedFileName = new TextBox
            {
                Width = 300,
                Text = "Combined_Sheets",
                Enabled = false
            };

            combinePanel.Controls.Add(lblCombinedName);
            combinePanel.Controls.Add(_txtCombinedFileName);

            layout.Controls.Add(lblFolder, 0, 0);
            layout.Controls.Add(_txtExportFolder, 1, 0);
            layout.Controls.Add(_btnBrowse, 2, 0);
            layout.Controls.Add(_rdSameFolder, 1, 1);
            layout.SetColumnSpan(_rdSameFolder, 2);
            layout.Controls.Add(_rdSplitByFormat, 1, 2);
            layout.SetColumnSpan(_rdSplitByFormat, 2);
            layout.Controls.Add(_chkCombinePdf, 1, 3);
            layout.SetColumnSpan(_chkCombinePdf, 2);
            layout.Controls.Add(combinePanel, 1, 4);
            layout.SetColumnSpan(combinePanel, 2);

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
                MultiSelect = true,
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
                Width = 200
            };

            var colFileName = new DataGridViewTextBoxColumn
            {
                Name = "colFileName",
                HeaderText = "Export Filename",
                Width = 250
            };

            var colFormat = new DataGridViewTextBoxColumn
            {
                Name = "colFormat",
                HeaderText = "Format",
                Width = 100
            };

            var colStatus = new DataGridViewTextBoxColumn
            {
                Name = "colStatus",
                HeaderText = "Status",
                Width = 100
            };

            var colMessage = new DataGridViewTextBoxColumn
            {
                Name = "colMessage",
                HeaderText = "Message",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            };

            _gridPreview.Columns.AddRange(new DataGridViewColumn[]
            {
                colSheet, colName, colFileName, colFormat, colStatus, colMessage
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
                ColumnCount = 2,
                Padding = new Padding(12)
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 80));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));

            _lblProgress = new Label
            {
                Text = "Ready to export",
                Dock = DockStyle.Fill,
                Font = UITheme.Fonts.H2,
                ForeColor = UITheme.Colorx.PrimaryLime,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _lblElapsedTime = new Label
            {
                Text = "",
                Dock = DockStyle.Fill,
                Font = UITheme.Fonts.Label,
                ForeColor = UITheme.Colorx.TextSecondary,
                TextAlign = ContentAlignment.MiddleRight
            };

            _progressBar = new ProgressBar
            {
                Dock = DockStyle.Fill,
                Height = 30,
                Style = ProgressBarStyle.Continuous
            };

            layout.Controls.Add(_lblProgress, 0, 0);
            layout.Controls.Add(_lblElapsedTime, 1, 0);
            layout.Controls.Add(_progressBar, 0, 1);
            layout.SetColumnSpan(_progressBar, 2);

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
                ColumnCount = 5,
                Padding = new Padding(12, 10, 12, 10)
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _btnOpenFolder = new Button
            {
                Text = "OPEN FOLDER",
                Width = 130,
                Height = UITheme.Metrics.ButtonH,
                Enabled = false,
                Margin = new Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonAccent(_btnOpenFolder);
            _btnOpenFolder.Click += OnOpenFolderClick;

            _btnRetryFailed = new Button
            {
                Text = "RETRY FAILED",
                Width = 130,
                Height = UITheme.Metrics.ButtonH,
                Enabled = false,
                Margin = new Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonNeutral(_btnRetryFailed);
            _btnRetryFailed.Click += OnRetryFailedClick;

            _btnExport = new Button
            {
                Text = "START EXPORT",
                Width = 140,
                Height = UITheme.Metrics.ButtonH,
                Margin = new Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonPrimary(_btnExport);
            _btnExport.Click += OnExportClick;

            _btnCancel = new Button
            {
                Text = "CANCEL",
                Width = 100,
                Height = UITheme.Metrics.ButtonH,
                Margin = new Padding(8, 0, 0, 0),
                Enabled = false
            };
            UITheme.StyleButtonDanger(_btnCancel);
            _btnCancel.Click += OnCancelClick;

            layout.Controls.Add(new WinForms.Panel(), 0, 0);
            layout.Controls.Add(_btnOpenFolder, 1, 0);
            layout.Controls.Add(_btnRetryFailed, 2, 0);
            layout.Controls.Add(_btnExport, 3, 0);
            layout.Controls.Add(_btnCancel, 4, 0);

            _actionPanel.Controls.Add(layout);
        }

        private void LoadSettings()
        {
            // Set default export folder to user's Documents
            var documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            _txtExportFolder.Text = Path.Combine(documentsPath, "Revit Exports");
            _config.ExportFolder = _txtExportFolder.Text;
        }

        private void RefreshPreview()
        {
            _gridPreview.SuspendLayout();
            _gridPreview.Rows.Clear();
            _failedSheets.Clear();
            _btnRetryFailed.Enabled = false;

            var selectedSheets = _config.SelectedSheets;
            if (!selectedSheets.Any())
            {
                _lblProgress.Text = "No sheets selected for export";
                _gridPreview.ResumeLayout();
                return;
            }

            var format = GetFormatString();

            foreach (var sheet in selectedSheets)
            {
                var row = new DataGridViewRow();
                row.CreateCells(_gridPreview);
                row.Tag = sheet;

                row.Cells[0].Value = sheet.SheetNumber;
                row.Cells[1].Value = sheet.SheetName;
                row.Cells[2].Value = sheet.GeneratedFileName;
                row.Cells[3].Value = format;
                row.Cells[4].Value = sheet.Status.ToString();
                row.Cells[5].Value = sheet.StatusMessage;

                // Restore color if already exported
                if (sheet.Status == ExportStatus.Success)
                {
                    row.DefaultCellStyle.ForeColor = UITheme.Colorx.Success;
                }
                else if (sheet.Status == ExportStatus.Failed)
                {
                    row.DefaultCellStyle.ForeColor = UITheme.Colorx.Error;
                    _failedSheets.Add(sheet);
                }

                _gridPreview.Rows.Add(row);
            }

            _gridPreview.ResumeLayout();

            _lblProgress.Text = $"Ready to export {selectedSheets.Count} sheets";
            _lblElapsedTime.Text = "";
            _progressBar.Value = 0;
            _progressBar.Maximum = selectedSheets.Count;

            // Enable retry button if there are failed sheets
            _btnRetryFailed.Enabled = _failedSheets.Any();
        }

        private string GetFormatString()
        {
            if (_chkCombinePdf.Checked && _config.ExportPdf)
            {
                if (_config.ExportDwg)
                    return "Combined PDF + DWG";
                return "Combined PDF";
            }

            if (_config.ExportPdf && _config.ExportDwg)
                return "PDF + DWG";
            else if (_config.ExportPdf)
                return "PDF";
            else if (_config.ExportDwg)
                return "DWG";
            else
                return "None";
        }

        private void OnCombinePdfChanged(object sender, EventArgs e)
        {
            _txtCombinedFileName.Enabled = _chkCombinePdf.Checked;

            if (_chkCombinePdf.Checked && string.IsNullOrWhiteSpace(_txtCombinedFileName.Text))
            {
                _txtCombinedFileName.Text = "Combined_Sheets";
            }

            RefreshPreview();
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

            // Check for duplicates (only if not combining)
            if (!_chkCombinePdf.Checked)
            {
                var duplicates = _config.GetDuplicateFileNames();
                if (duplicates.Any())
                {
                    var msg = $"Duplicate filenames detected:\n\n{string.Join("\n", duplicates.Take(5))}";
                    if (duplicates.Count > 5)
                        msg += $"\n... and {duplicates.Count - 5} more";

                    msg += "\n\nContinue with export? Duplicate files will overwrite each other.";

                    if (!ThemedMessageBox.Confirm("Duplicate Filenames", msg))
                        return;
                }
            }

            // Start export with all selected sheets
            StartExport(_config.SelectedSheets);
        }

        private void OnRetryFailedClick(object sender, EventArgs e)
        {
            if (_isExporting)
                return;

            if (!_failedSheets.Any())
            {
                ThemedMessageBox.ShowInfo("Retry Failed", "No failed sheets to retry.");
                return;
            }

            var msg = $"Retry export for {_failedSheets.Count} failed sheet(s)?";
            if (!ThemedMessageBox.Confirm("Retry Failed Sheets", msg))
                return;

            // Reset status for failed sheets
            foreach (var sheet in _failedSheets)
            {
                sheet.ResetStatus();
                UpdateGridRow(sheet, ExportStatus.Pending, "");
            }

            // Start export with only failed sheets
            StartExport(_failedSheets.ToList());
        }

        private void StartExport(List<SheetInfo> sheetsToExport)
        {
            _isExporting = true;
            _cancelRequested = false;
            _exportStartTime = DateTime.Now;

            // Update UI state
            SetExportingState(true);

            // Initialize logger
            DebugLogger.Initialize("SheetExport");
            DebugLogger.LogExportStart(sheetsToExport.Count, _config.ExportPdf, _config.ExportDwg);
            DebugLogger.LogConfiguration(_config.ExportFolder, _config.NamingRule.GetDisplayString());

            if (_chkCombinePdf.Checked)
            {
                DebugLogger.Info($"Combined PDF mode: {_txtCombinedFileName.Text}.pdf");
            }

            // Save folder settings
            _config.SaveInSameFolder = _rdSameFolder.Checked;
            _config.EnsureExportFoldersExist();

            // Reset statistics for this export run
            _config.StartExport();

            // Clear failed sheets list
            _failedSheets.Clear();

            // Update progress bar
            _progressBar.Maximum = sheetsToExport.Count;
            _progressBar.Value = 0;

            // Start elapsed timer
            _elapsedTimer.Start();

            // Handle combined PDF export first
            if (_chkCombinePdf.Checked && _config.ExportPdf)
            {
                ExportCombinedPdf(sheetsToExport);
            }

            // Export individual files
            bool exportIndividualPdf = _config.ExportPdf && !_chkCombinePdf.Checked;

            for (int i = 0; i < sheetsToExport.Count; i++)
            {
                // Check for cancellation
                if (_cancelRequested)
                {
                    DebugLogger.Info("Export cancelled by user");
                    break;
                }

                var sheet = sheetsToExport[i];

                // Update progress
                UpdateProgress(i + 1, sheetsToExport.Count, sheet.SheetNumber);

                // Update grid row to show exporting
                sheet.MarkExporting();
                UpdateGridRow(sheet, ExportStatus.Exporting, "Exporting...");

                // Process pending Windows messages to keep UI responsive
                ProcessUIMessages();

                bool pdfSuccess = true;
                bool dwgSuccess = true;

                try
                {
                    // PDF Export (individual files only if not combined)
                    if (exportIndividualPdf)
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

                    // Determine overall success
                    bool overallSuccess = pdfSuccess && dwgSuccess;

                    // For combined PDF mode, PDF success is determined by the combined export
                    if (_chkCombinePdf.Checked && _config.ExportPdf)
                    {
                        overallSuccess = dwgSuccess;
                        if (!_config.ExportDwg)
                        {
                            overallSuccess = true;
                        }
                    }

                    // Update sheet status
                    if (overallSuccess)
                    {
                        sheet.MarkSuccess("Exported successfully");
                        UpdateGridRow(sheet, ExportStatus.Success, "Exported successfully");
                    }
                    else
                    {
                        var failedFormats = new List<string>();
                        if (!pdfSuccess && exportIndividualPdf) failedFormats.Add("PDF");
                        if (!dwgSuccess) failedFormats.Add("DWG");
                        var errorMsg = $"Failed: {string.Join(", ", failedFormats)}";
                        sheet.MarkFailed(errorMsg);
                        UpdateGridRow(sheet, ExportStatus.Failed, errorMsg);
                        _failedSheets.Add(sheet);
                    }
                }
                catch (Exception ex)
                {
                    sheet.MarkFailed(ex.Message);
                    UpdateGridRow(sheet, ExportStatus.Failed, ex.Message);
                    _failedSheets.Add(sheet);
                    DebugLogger.Error($"Export failed for {sheet.SheetNumber}", ex);
                }

                _config.UpdateStatistics(sheet);
                _progressBar.Value = i + 1;

                // Process messages after each sheet
                ProcessUIMessages();
            }

            // Complete export
            ExportCompleted();
        }

        /// <summary>
        /// Process pending Windows messages to keep UI responsive.
        /// This is more efficient than Application.DoEvents() as it's targeted.
        /// </summary>
        private void ProcessUIMessages()
        {
            // Process all pending messages
            Application.DoEvents();

            // Give the UI thread a tiny break
            System.Threading.Thread.Sleep(1);
        }

        /// <summary>
        /// Update progress display
        /// </summary>
        private void UpdateProgress(int current, int total, string sheetNumber)
        {
            _lblProgress.Text = $"Exporting {current} of {total}: {sheetNumber}";
        }

        /// <summary>
        /// Set UI state for exporting/not exporting
        /// </summary>
        private void SetExportingState(bool isExporting)
        {
            _btnExport.Enabled = !isExporting;
            _btnRetryFailed.Enabled = !isExporting;
            _btnBrowse.Enabled = !isExporting;
            _btnCancel.Enabled = isExporting;
            _btnOpenFolder.Enabled = !isExporting;
            _rdSameFolder.Enabled = !isExporting;
            _rdSplitByFormat.Enabled = !isExporting;
            _chkCombinePdf.Enabled = !isExporting;
            _txtCombinedFileName.Enabled = !isExporting && _chkCombinePdf.Checked;
        }

        private void ExportCombinedPdf(List<SheetInfo> sheets)
        {
            try
            {
                _lblProgress.Text = "Creating combined PDF...";
                ProcessUIMessages();

                var pdfFolder = _config.GetPdfFolder();
                var combinedFileName = SanitizeFileName(_txtCombinedFileName.Text);
                var combinedPath = Path.Combine(pdfFolder, combinedFileName + ".pdf");

                DebugLogger.Info($"Exporting combined PDF to: {combinedPath}");

                var success = _pdfExporter.ExportSheetsToCombinedPdf(sheets, _config.PdfSettings, combinedPath);

                if (success)
                {
                    DebugLogger.Info("Combined PDF exported successfully");
                    ThemedMessageBox.ShowInfo("Combined PDF",
                        $"Combined PDF created successfully:\n{combinedFileName}.pdf");
                }
                else
                {
                    DebugLogger.Error("Combined PDF export failed");
                    ThemedMessageBox.ShowWarning("Combined PDF",
                        "Failed to create combined PDF. Individual exports will continue.");
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Combined PDF export error", ex);
                ThemedMessageBox.ShowError("Combined PDF Error",
                    $"Error creating combined PDF:\n{ex.Message}");
            }
        }

        /// <summary>
        /// Sanitize filename by removing invalid characters.
        /// </summary>
        private string SanitizeFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return "Combined_Sheets";

            var invalidChars = Path.GetInvalidFileNameChars();
            var result = new System.Text.StringBuilder(fileName.Length);

            foreach (var c in fileName)
            {
                if (Array.IndexOf(invalidChars, c) < 0)
                    result.Append(c);
                else
                    result.Append('_');
            }

            var sanitized = result.ToString().Trim();

            // Remove consecutive underscores
            while (sanitized.Contains("__"))
                sanitized = sanitized.Replace("__", "_");

            return string.IsNullOrEmpty(sanitized) ? "Combined_Sheets" : sanitized;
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

                    // Ensure the row is visible during export
                    if (status == ExportStatus.Exporting)
                    {
                        _gridPreview.FirstDisplayedScrollingRowIndex = row.Index;
                    }

                    break;
                }
            }
        }

        private void ExportCompleted()
        {
            _isExporting = false;
            _elapsedTimer.Stop();
            _config.CompleteExport();

            var duration = _config.GetExportDuration() ?? TimeSpan.Zero;
            DebugLogger.LogExportComplete(_config.SuccessCount, _config.FailedCount,
                _config.SelectedSheets.Count, duration);

            // Update UI
            _lblProgress.Text = _cancelRequested
                ? $"Export cancelled. {_config.SuccessCount} completed, {_config.FailedCount} failed."
                : _config.GetExportSummary();

            _lblElapsedTime.Text = $"Total: {duration:mm\\:ss}";
            _progressBar.Value = _progressBar.Maximum;

            // Reset UI state
            SetExportingState(false);
            _btnOpenFolder.Enabled = true;

            // Enable retry button if there are failed sheets
            _btnRetryFailed.Enabled = _failedSheets.Any();

            // Show summary
            if (_cancelRequested)
            {
                ThemedMessageBox.ShowWarning("Export Cancelled",
                    $"Export was cancelled.\n\n" +
                    $"Completed: {_config.SuccessCount}\n" +
                    $"Failed: {_config.FailedCount}\n" +
                    $"Remaining: {_config.SelectedSheets.Count - _config.TotalProcessed}");
            }
            else if (_failedSheets.Any())
            {
                var msg = $"{_config.GetExportSummary()}\n\nWould you like to retry the {_failedSheets.Count} failed sheet(s)?";

                if (ThemedMessageBox.Confirm("Export Complete", msg))
                {
                    OnRetryFailedClick(null, EventArgs.Empty);
                    return;
                }
            }
            else
            {
                ThemedMessageBox.ShowInfo("Export Complete", _config.GetExportSummary());
            }

            // Cleanup old logs
            DebugLogger.CleanupOldLogs();
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            if (!_isExporting)
                return;

            if (ThemedMessageBox.Confirm("Cancel Export", "Are you sure you want to cancel the export?\n\nSheets already exported will be kept."))
            {
                _cancelRequested = true;
                _lblProgress.Text = "Cancelling after current sheet...";
                _btnCancel.Enabled = false; // Prevent multiple clicks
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
                else
                {
                    ThemedMessageBox.ShowWarning("Folder Not Found",
                        $"The export folder does not exist:\n{_config.ExportFolder}");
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

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _elapsedTimer?.Stop();
                _elapsedTimer?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}