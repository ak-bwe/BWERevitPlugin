using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BWERevitPlugin.UI;
using BWERevitPlugin.Tools.SheetExport.Models;
using BWERevitPlugin.Tools.SheetExport.Services;

// Namespace aliases to resolve conflicts between Revit and WinForms
using WinForms = System.Windows.Forms;

namespace BWERevitPlugin.Tools.SheetExport.Controls
{
    /// <summary>
    /// Popup dialog for configuring file naming convention
    /// Triggered by clicking the "Custom File Name" column header in SelectionTab
    /// </summary>
    public class NamingPopup : WinForms.Form
    {
        private readonly SheetExportConfig _config;
        private readonly ParameterService _paramService;
        private readonly NamingEngine _namingEngine;
        private readonly SheetCollector _sheetCollector;

        // UI Controls - Available Parameters
        private WinForms.Panel _availableParamsPanel;
        private ListBox _lstAvailableParams;
        private TextBox _txtParamSearch;

        // UI Controls - Controls
        private WinForms.Panel _controlsPanel;
        private Button _btnAdd;
        private Button _btnRemove;
        private Button _btnMoveUp;
        private Button _btnMoveDown;

        // UI Controls - Selected Tokens
        private WinForms.Panel _selectedTokensPanel;
        private DataGridView _gridTokens;
        private ComboBox _cmbSeparator;
        private Label _lblPreview;

        // UI Controls - Dialog buttons
        private Button _btnOk;
        private Button _btnCancel;

        private List<ParameterInfo> _availableParameters;

        /// <summary>
        /// Event raised when naming configuration changes (for live preview updates)
        /// </summary>
        public event EventHandler NamingChanged;

        public NamingPopup(SheetExportConfig config, ParameterService paramService,
            NamingEngine namingEngine, SheetCollector sheetCollector)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _paramService = paramService ?? throw new ArgumentNullException(nameof(paramService));
            _namingEngine = namingEngine ?? throw new ArgumentNullException(nameof(namingEngine));
            _sheetCollector = sheetCollector ?? throw new ArgumentNullException(nameof(sheetCollector));

            _availableParameters = new List<ParameterInfo>();

            InitializeDialog();
            BuildUI();
            LoadParameters();
        }

        private void InitializeDialog()
        {
            Text = "Configure File Naming";
            Size = new Size(900, 550);
            MinimumSize = new Size(800, 450);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = UITheme.Colorx.Paper;
        }

        private void BuildUI()
        {
            // Main layout: content area + button panel
            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1,
                Padding = new Padding(0)
            };
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Content
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60)); // Buttons

            // Content layout: 3 columns
            var contentLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 1,
                ColumnCount = 3,
                Padding = new Padding(UITheme.Metrics.OuterMargin)
            };
            contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));  // Available params
            contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150)); // Controls
            contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));  // Selected tokens

            BuildAvailableParamsPanel();
            BuildControlsPanel();
            BuildSelectedTokensPanel();

            contentLayout.Controls.Add(_availableParamsPanel, 0, 0);
            contentLayout.Controls.Add(_controlsPanel, 1, 0);
            contentLayout.Controls.Add(_selectedTokensPanel, 2, 0);

            // Button panel
            var buttonPanel = BuildButtonPanel();

            mainLayout.Controls.Add(contentLayout, 0, 0);
            mainLayout.Controls.Add(buttonPanel, 0, 1);

            Controls.Add(mainLayout);
        }

        private void BuildAvailableParamsPanel()
        {
            _availableParamsPanel = new WinForms.Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.Colorx.Panel,
                BorderStyle = BorderStyle.FixedSingle
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                Padding = new Padding(12)
            };

            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Title
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Search
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // List

            var lblTitle = new Label
            {
                Text = "Available Parameters",
                Font = UITheme.Fonts.H2,
                ForeColor = UITheme.Colorx.LogoBlack,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 8)
            };

            _txtParamSearch = new TextBox
            {
                Dock = DockStyle.Top,
                Margin = new Padding(0, 0, 0, 8),
                Text = "Search...",
                ForeColor = Color.Gray
            };
            _txtParamSearch.GotFocus += (s, e) =>
            {
                if (_txtParamSearch.Text == "Search...")
                {
                    _txtParamSearch.Text = "";
                    _txtParamSearch.ForeColor = UITheme.Colorx.Text;
                }
            };
            _txtParamSearch.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_txtParamSearch.Text))
                {
                    _txtParamSearch.Text = "Search...";
                    _txtParamSearch.ForeColor = Color.Gray;
                }
            };
            _txtParamSearch.TextChanged += OnParamSearchChanged;

            _lstAvailableParams = new ListBox
            {
                Dock = DockStyle.Fill,
                SelectionMode = SelectionMode.One,
                BorderStyle = BorderStyle.FixedSingle
            };
            _lstAvailableParams.DoubleClick += OnAddParameterClick;

            layout.Controls.Add(lblTitle, 0, 0);
            layout.Controls.Add(_txtParamSearch, 0, 1);
            layout.Controls.Add(_lstAvailableParams, 0, 2);

            _availableParamsPanel.Controls.Add(layout);
        }

        private void BuildControlsPanel()
        {
            _controlsPanel = new WinForms.Panel
            {
                Dock = DockStyle.Fill,
                MinimumSize = new Size(130, 0)
            };

            var layout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(5, 80, 5, 0), // Top padding to center vertically
                AutoScroll = false
            };

            _btnAdd = new Button
            {
                Text = "ADD →",
                Size = new Size(130, UITheme.Metrics.ButtonH),
                Margin = new Padding(0, 0, 0, 8)
            };
            UITheme.StyleButtonPrimary(_btnAdd);
            _btnAdd.Click += OnAddParameterClick;

            _btnRemove = new Button
            {
                Text = "REMOVE",
                Size = new Size(130, UITheme.Metrics.ButtonH),
                Margin = new Padding(0, 0, 0, 8)
            };
            UITheme.StyleButtonDanger(_btnRemove);
            _btnRemove.Click += OnRemoveClick;

            _btnMoveUp = new Button
            {
                Text = "▲ UP",
                Size = new Size(130, UITheme.Metrics.ButtonH),
                Margin = new Padding(0, 0, 0, 8)
            };
            UITheme.StyleButtonNeutral(_btnMoveUp);
            _btnMoveUp.Click += OnMoveUpClick;

            _btnMoveDown = new Button
            {
                Text = "▼ DOWN",
                Size = new Size(130, UITheme.Metrics.ButtonH),
                Margin = new Padding(0, 0, 0, 8)
            };
            UITheme.StyleButtonNeutral(_btnMoveDown);
            _btnMoveDown.Click += OnMoveDownClick;

            layout.Controls.Add(_btnAdd);
            layout.Controls.Add(_btnRemove);
            layout.Controls.Add(_btnMoveUp);
            layout.Controls.Add(_btnMoveDown);

            _controlsPanel.Controls.Add(layout);
        }

        private void BuildSelectedTokensPanel()
        {
            _selectedTokensPanel = new WinForms.Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.Colorx.Panel,
                BorderStyle = BorderStyle.FixedSingle
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 4,
                ColumnCount = 1,
                Padding = new Padding(12)
            };

            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));    // Title
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 70)); // Grid
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));    // Separator
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 30)); // Preview

            var lblTitle = new Label
            {
                Text = "Naming Pattern (in order)",
                Font = UITheme.Fonts.H2,
                ForeColor = UITheme.Colorx.LogoBlack,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 8)
            };

            BuildTokensGrid();

            // Separator row
            var sepPanel = new WinForms.Panel { Dock = DockStyle.Top, Height = 40 };
            var sepLayout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            var lblSep = new Label
            {
                Text = "Separator:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 8, 0)
            };
            _cmbSeparator = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 80
            };
            _cmbSeparator.Items.AddRange(new object[] { "_", "-", " ", "" });
            _cmbSeparator.SelectedIndex = 0;

            // Set initial separator from config
            var currentSep = _config.NamingRule?.Separator ?? "_";
            var sepIndex = _cmbSeparator.Items.IndexOf(currentSep);
            if (sepIndex >= 0) _cmbSeparator.SelectedIndex = sepIndex;

            _cmbSeparator.SelectedIndexChanged += OnSeparatorChanged;
            sepLayout.Controls.Add(lblSep);
            sepLayout.Controls.Add(_cmbSeparator);
            sepPanel.Controls.Add(sepLayout);

            BuildPreviewPanel();

            layout.Controls.Add(lblTitle, 0, 0);
            layout.Controls.Add(_gridTokens, 0, 1);
            layout.Controls.Add(sepPanel, 0, 2);
            layout.Controls.Add(_previewPanel, 0, 3);

            _selectedTokensPanel.Controls.Add(layout);
        }

        private void BuildTokensGrid()
        {
            _gridTokens = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BorderStyle = BorderStyle.FixedSingle
            };

            var colParam = new DataGridViewTextBoxColumn
            {
                Name = "colParam",
                HeaderText = "Parameter",
                Width = 150,
                ReadOnly = true
            };

            var colPrefix = new DataGridViewTextBoxColumn
            {
                Name = "colPrefix",
                HeaderText = "Prefix",
                Width = 70,
                ReadOnly = false
            };

            var colSuffix = new DataGridViewTextBoxColumn
            {
                Name = "colSuffix",
                HeaderText = "Suffix",
                Width = 70,
                ReadOnly = false
            };

            var colSample = new DataGridViewTextBoxColumn
            {
                Name = "colSample",
                HeaderText = "Sample Value",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                ReadOnly = true
            };

            _gridTokens.Columns.AddRange(new[] { colParam, colPrefix, colSuffix, colSample });
            _gridTokens.CellValueChanged += OnTokenCellChanged;
            _gridTokens.CellEndEdit += (s, e) => _gridTokens.CommitEdit(DataGridViewDataErrorContexts.Commit);

            UITheme.ApplyGridTheme(_gridTokens);
        }

        private WinForms.Panel _previewPanel;

        private void BuildPreviewPanel()
        {
            _previewPanel = new WinForms.Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(12)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1
            };

            var lblTitle = new Label
            {
                Text = "Custom Name Preview:",
                Font = UITheme.Fonts.Label,
                ForeColor = UITheme.Colorx.PrimaryGrey,
                AutoSize = true
            };

            _lblPreview = new Label
            {
                Dock = DockStyle.Fill,
                Font = UITheme.Fonts.H2,
                ForeColor = UITheme.Colorx.PrimaryLime,
                Text = "[No tokens added]"
            };

            layout.Controls.Add(lblTitle, 0, 0);
            layout.Controls.Add(_lblPreview, 0, 1);

            _previewPanel.Controls.Add(layout);
        }

        private WinForms.Panel BuildButtonPanel()
        {
            var panel = new WinForms.Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.Colorx.Panel,
                BorderStyle = BorderStyle.FixedSingle
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 1,
                ColumnCount = 3,
                Padding = new Padding(UITheme.Metrics.OuterMargin, 10, UITheme.Metrics.OuterMargin, 10)
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); // Spacer
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));     // Cancel
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));     // OK

            _btnCancel = new Button
            {
                Text = "CANCEL",
                Width = 100,
                Height = UITheme.Metrics.ButtonH,
                Margin = new Padding(0, 0, 10, 0),
                DialogResult = DialogResult.Cancel
            };
            UITheme.StyleButtonNeutral(_btnCancel);

            _btnOk = new Button
            {
                Text = "OK",
                Width = 100,
                Height = UITheme.Metrics.ButtonH,
                DialogResult = DialogResult.OK
            };
            UITheme.StyleButtonPrimary(_btnOk);

            layout.Controls.Add(new Label(), 0, 0); // Spacer
            layout.Controls.Add(_btnCancel, 1, 0);
            layout.Controls.Add(_btnOk, 2, 0);

            panel.Controls.Add(layout);

            AcceptButton = _btnOk;
            CancelButton = _btnCancel;

            return panel;
        }

        private void LoadParameters()
        {
            try
            {
                // Ensure parameters are loaded for sheets
                _sheetCollector.LoadAllParameters(_config.AllSheets);

                _availableParameters = _paramService.GetAvailableParameters(_config.AllSheets);
                RefreshAvailableParamsList();

                // If no tokens configured yet, add recommended defaults
                if (_config.NamingRule.Tokens.Count == 0)
                {
                    var recommended = _paramService.GetRecommendedNamingParameters(_config.AllSheets);
                    foreach (var param in recommended.Take(2))
                    {
                        _config.NamingRule.AddToken(param.Name);
                    }
                }

                RefreshTokensGrid();
                UpdatePreview();
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Failed to load parameters in NamingPopup", ex);
            }
        }

        private void RefreshAvailableParamsList()
        {
            var searchText = _txtParamSearch.Text.Trim();
            var filtered = string.IsNullOrWhiteSpace(searchText) || searchText == "Search..."
                ? _availableParameters
                : _paramService.SearchParameters(_availableParameters, searchText);

            _lstAvailableParams.Items.Clear();
            foreach (var param in filtered)
            {
                _lstAvailableParams.Items.Add(param);
            }
        }

        private void RefreshTokensGrid()
        {
            _gridTokens.Rows.Clear();

            var sampleValues = _paramService.GetSampleValues(_config.AllSheets);

            foreach (var token in _config.NamingRule.Tokens.OrderBy(t => t.Order))
            {
                var row = new DataGridViewRow();
                row.CreateCells(_gridTokens);
                row.Tag = token;

                row.Cells[0].Value = token.ParameterName;
                row.Cells[1].Value = token.Prefix;
                row.Cells[2].Value = token.Suffix;
                row.Cells[3].Value = sampleValues.ContainsKey(token.ParameterName)
                    ? sampleValues[token.ParameterName]
                    : "[No value]";

                _gridTokens.Rows.Add(row);
            }
        }

        private void UpdatePreview()
        {
            if (_config.NamingRule.Tokens.Count == 0)
            {
                _lblPreview.Text = "[No tokens added]";
                return;
            }

            var sampleValues = _paramService.GetSampleValues(_config.AllSheets);
            _lblPreview.Text = _config.NamingRule.GeneratePreview(sampleValues);

            // Generate file names for all sheets
            _config.GenerateFileNames();

            // Raise event for live preview updates
            NamingChanged?.Invoke(this, EventArgs.Empty);
        }

        #region Event Handlers

        private void OnParamSearchChanged(object sender, EventArgs e)
        {
            RefreshAvailableParamsList();
        }

        private void OnAddParameterClick(object sender, EventArgs e)
        {
            if (_lstAvailableParams.SelectedItem == null)
                return;

            var param = _lstAvailableParams.SelectedItem as ParameterInfo;
            if (param == null)
                return;

            // Check if already added
            if (_config.NamingRule.Tokens.Any(t => t.ParameterName == param.Name))
            {
                ThemedMessageBox.ShowInfo("Already Added",
                    "This parameter is already in the naming pattern.");
                return;
            }

            _config.NamingRule.AddToken(param.Name);
            RefreshTokensGrid();
            UpdatePreview();
        }

        private void OnRemoveClick(object sender, EventArgs e)
        {
            if (_gridTokens.CurrentRow == null)
                return;

            var index = _gridTokens.CurrentRow.Index;
            _config.NamingRule.RemoveToken(index);
            RefreshTokensGrid();
            UpdatePreview();
        }

        private void OnMoveUpClick(object sender, EventArgs e)
        {
            if (_gridTokens.CurrentRow == null || _gridTokens.CurrentRow.Index == 0)
                return;

            var index = _gridTokens.CurrentRow.Index;
            _config.NamingRule.MoveTokenUp(index);
            RefreshTokensGrid();

            // Maintain selection on the moved row (now at index - 1)
            if (_gridTokens.Rows.Count > 0 && index - 1 >= 0)
            {
                _gridTokens.ClearSelection();
                _gridTokens.Rows[index - 1].Selected = true;
                _gridTokens.CurrentCell = _gridTokens.Rows[index - 1].Cells[0];
            }

            UpdatePreview();
        }

        private void OnMoveDownClick(object sender, EventArgs e)
        {
            if (_gridTokens.CurrentRow == null ||
                _gridTokens.CurrentRow.Index == _gridTokens.Rows.Count - 1)
                return;

            var index = _gridTokens.CurrentRow.Index;
            _config.NamingRule.MoveTokenDown(index);
            RefreshTokensGrid();

            // Maintain selection on the moved row (now at index + 1)
            if (_gridTokens.Rows.Count > 0 && index + 1 < _gridTokens.Rows.Count)
            {
                _gridTokens.ClearSelection();
                _gridTokens.Rows[index + 1].Selected = true;
                _gridTokens.CurrentCell = _gridTokens.Rows[index + 1].Cells[0];
            }

            UpdatePreview();
        }

        private void OnSeparatorChanged(object sender, EventArgs e)
        {
            _config.NamingRule.Separator = _cmbSeparator.SelectedItem.ToString();
            UpdatePreview();
        }

        private void OnTokenCellChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            var row = _gridTokens.Rows[e.RowIndex];
            var token = row.Tag as NamingToken;

            if (token == null)
                return;

            // Update prefix/suffix
            if (e.ColumnIndex == 1) // Prefix
            {
                token.Prefix = row.Cells[1].Value?.ToString() ?? "";
            }
            else if (e.ColumnIndex == 2) // Suffix
            {
                token.Suffix = row.Cells[2].Value?.ToString() ?? "";
            }

            UpdatePreview();
        }

        #endregion
    }
}