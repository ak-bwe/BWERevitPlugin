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
    /// Tab 2: Naming Convention Builder with parameter tokens
    /// </summary>
    public class NamingTab : WinForms.UserControl
    {
        private readonly SheetExportConfig _config;
        private readonly ParameterService _paramService;
        private readonly NamingEngine _namingEngine;
        private readonly SheetCollector _sheetCollector;
        private SelectionTab _selectionTab; // Reference to update previews

        // UI Controls
        private TableLayoutPanel _mainLayout;
        private WinForms.Panel _availableParamsPanel;
        private ListBox _lstAvailableParams;
        private TextBox _txtParamSearch;
        private WinForms.Panel _selectedTokensPanel;
        private DataGridView _gridTokens;
        private WinForms.Panel _controlsPanel;
        private Button _btnAdd;
        private Button _btnRemove;
        private Button _btnMoveUp;
        private Button _btnMoveDown;
        private WinForms.Panel _previewPanel;
        private Label _lblPreview;
        private ComboBox _cmbSeparator;

        private List<ParameterInfo> _availableParameters;

        public NamingTab(SheetExportConfig config, ParameterService paramService, NamingEngine namingEngine, SheetCollector sheetCollector)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _paramService = paramService ?? throw new ArgumentNullException(nameof(paramService));
            _namingEngine = namingEngine ?? throw new ArgumentNullException(nameof(namingEngine));
            _sheetCollector = sheetCollector ?? throw new ArgumentNullException(nameof(sheetCollector));

            _availableParameters = new List<ParameterInfo>();

            InitializeComponent();
            LoadParameters();
        }

        public void SetSelectionTabReference(SelectionTab selectionTab)
        {
            _selectionTab = selectionTab;
        }

        private void InitializeComponent()
        {
            _mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 1,
                ColumnCount = 3,
                Padding = new Padding(UITheme.Metrics.OuterMargin)
            };

            // Fixed: Increased middle column width from 100 to 140 for button visibility
            _mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30)); // Available params
            _mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170)); // Controls - fixed width for buttons
            _mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70)); // Selected tokens + preview

            Controls.Add(_mainLayout);

            BuildAvailableParamsPanel();
            BuildControlsPanel();
            BuildSelectedTokensPanel();

            _mainLayout.Controls.Add(_availableParamsPanel, 0, 0);
            _mainLayout.Controls.Add(_controlsPanel, 1, 0);
            _mainLayout.Controls.Add(_selectedTokensPanel, 2, 0);

            UITheme.ApplyTheme(this);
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
                Text = "Search parameters...",
                ForeColor = System.Drawing.Color.Gray
            };
            _txtParamSearch.GotFocus += (s, e) =>
            {
                if (_txtParamSearch.Text == "Search parameters...")
                {
                    _txtParamSearch.Text = "";
                    _txtParamSearch.ForeColor = UITheme.Colorx.Text;
                }
            };
            _txtParamSearch.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_txtParamSearch.Text))
                {
                    _txtParamSearch.Text = "Search parameters...";
                    _txtParamSearch.ForeColor = System.Drawing.Color.Gray;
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
                MinimumSize = new Size(130, 0) // Ensure minimum width
            };

            // Use FlowLayoutPanel for simpler vertical stacking
            var layout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(5, 100, 5, 0), // Top padding to center vertically
                AutoScroll = false
            };

            _btnAdd = new Button
            {
                Text = "ADD →",
                Size = new Size(138, UITheme.Metrics.ButtonH),
                Margin = new Padding(0, 0, 0, 8)
            };
            UITheme.StyleButtonPrimary(_btnAdd);
            _btnAdd.Click += OnAddParameterClick;

            _btnRemove = new Button
            {
                Text = "REMOVE",
                Size = new Size(138, UITheme.Metrics.ButtonH),
                Margin = new Padding(0, 0, 0, 8)
            };
            UITheme.StyleButtonDanger(_btnRemove);
            _btnRemove.Click += OnRemoveClick;

            _btnMoveUp = new Button
            {
                Text = "▲ UP",
                Size = new Size(138, UITheme.Metrics.ButtonH),
                Margin = new Padding(0, 0, 0, 8)
            };
            UITheme.StyleButtonNeutral(_btnMoveUp);
            _btnMoveUp.Click += OnMoveUpClick;

            _btnMoveDown = new Button
            {
                Text = "▼ DOWN",
                Size = new Size(138, UITheme.Metrics.ButtonH),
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

            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Title
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 70)); // Grid
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Separator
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

            var sepPanel = new WinForms.Panel { Dock = DockStyle.Top, Height = 40 };
            var sepLayout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            var lblSep = new Label { Text = "Separator:", AutoSize = true, Anchor = AnchorStyles.Left };
            _cmbSeparator = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 100
            };
            _cmbSeparator.Items.AddRange(new object[] { "_", "-", " ", "" });
            _cmbSeparator.SelectedIndex = 0;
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
                Width = 200,
                ReadOnly = true
            };

            var colPrefix = new DataGridViewTextBoxColumn
            {
                Name = "colPrefix",
                HeaderText = "Prefix",
                Width = 80,
                ReadOnly = false
            };

            var colSuffix = new DataGridViewTextBoxColumn
            {
                Name = "colSuffix",
                HeaderText = "Suffix",
                Width = 80,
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

            UITheme.ApplyGridTheme(_gridTokens);
        }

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
                Text = "Preview:",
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

        private void LoadParameters()
        {
            try
            {
                // Load full parameters for all sheets (lazy load - only happens once)
                _sheetCollector.LoadAllParameters(_config.AllSheets);

                _availableParameters = _paramService.GetAvailableParameters(_config.AllSheets);
                RefreshAvailableParamsList();

                // Initialize with recommended parameters
                var recommended = _paramService.GetRecommendedNamingParameters(_config.AllSheets);
                foreach (var param in recommended.Take(2)) // Add first 2 recommended
                {
                    _config.NamingRule.AddToken(param.Name);
                }

                RefreshTokensGrid();
                UpdatePreview();
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Failed to load parameters", ex);
            }
        }

        private void RefreshAvailableParamsList()
        {
            var searchText = _txtParamSearch.Text.Trim();
            var filtered = string.IsNullOrWhiteSpace(searchText) || searchText == "Search parameters..."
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

            // Update config and selection tab preview
            _config.GenerateFileNames();
            // _selectionTab?.UpdatePreviewFilenames();
        }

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
                MessageBox.Show("Parameter already added to naming pattern.", "BWE Sheet Export",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            _gridTokens.ClearSelection();
            _gridTokens.Rows[index - 1].Selected = true;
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
            _gridTokens.ClearSelection();
            _gridTokens.Rows[index + 1].Selected = true;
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
    }
}