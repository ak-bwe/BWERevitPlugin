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
    /// Tab 1: Sheet Selection with View/Sheet Set filtering, multi-column sorting,
    /// and View/Sheet Set management (New Set, Add to Existing, Delete Set)
    /// </summary>
    public class SelectionTab : WinForms.UserControl
    {
        private readonly SheetExportConfig _config;
        private readonly SheetCollector _sheetCollector;

        // UI Controls
        private TableLayoutPanel _mainLayout;
        private WinForms.Panel _filterPanel;
        private ComboBox _cmbViewSheetSet;
        private TextBox _txtSearch;
        private Button _btnSearch;
        private Button _btnSaveVSSet;
        private ContextMenuStrip _saveVSSetMenu;
        private DataGridView _gridSheets;
        private WinForms.Panel _statusPanel;
        private Label _lblStatus;
        private Button _btnSelectAll;
        private Button _btnDeselectAll;

        private List<SheetInfo> _allSheets;
        private List<SheetInfo> _filteredSheets;

        public SelectionTab(SheetExportConfig config, SheetCollector sheetCollector)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _sheetCollector = sheetCollector ?? throw new ArgumentNullException(nameof(sheetCollector));

            _allSheets = new List<SheetInfo>();
            _filteredSheets = new List<SheetInfo>();

            InitializeComponent();
            LoadSheets();
        }

        private void InitializeComponent()
        {
            // Main layout
            _mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                Padding = new Padding(UITheme.Metrics.OuterMargin)
            };

            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));  // Filter panel
            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Grid
            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60)); // Status panel

            Controls.Add(_mainLayout);

            BuildFilterPanel();
            BuildSheetGrid();
            BuildStatusPanel();

            _mainLayout.Controls.Add(_filterPanel, 0, 0);
            _mainLayout.Controls.Add(_gridSheets, 0, 1);
            _mainLayout.Controls.Add(_statusPanel, 0, 2);

            UITheme.ApplyTheme(this);
        }

        private void BuildFilterPanel()
        {
            _filterPanel = new WinForms.Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.Colorx.Panel,
                BorderStyle = BorderStyle.FixedSingle
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 5,
                Padding = new Padding(12)
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Label
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));   // ComboBox
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Save V/S Set button
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));   // Search TextBox
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Search button

            // Row 1: View/Sheet Set filter + Save V/S Set button
            var lblViewSet = new Label
            {
                Text = "View/Sheet Set:",
                AutoSize = true,
                Anchor = AnchorStyles.Left
            };

            _cmbViewSheetSet = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbViewSheetSet.SelectedIndexChanged += OnViewSheetSetChanged;

            // Save V/S Set dropdown button
            BuildSaveVSSetButton();

            // Row 2: Search
            var lblSearch = new Label
            {
                Text = "Search:",
                AutoSize = true,
                Anchor = AnchorStyles.Left
            };

            _txtSearch = new TextBox
            {
                Dock = DockStyle.Fill,
                Text = "Search by sheet number or name...",
                ForeColor = System.Drawing.Color.Gray
            };
            _txtSearch.GotFocus += (s, e) =>
            {
                if (_txtSearch.Text == "Search by sheet number or name...")
                {
                    _txtSearch.Text = "";
                    _txtSearch.ForeColor = UITheme.Colorx.Text;
                }
            };
            _txtSearch.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_txtSearch.Text))
                {
                    _txtSearch.Text = "Search by sheet number or name...";
                    _txtSearch.ForeColor = System.Drawing.Color.Gray;
                }
            };
            _txtSearch.KeyDown += OnSearchKeyDown;

            _btnSearch = new Button
            {
                Text = "SEARCH",
                Width = 100,
                Height = UITheme.Metrics.ButtonH
            };
            UITheme.StyleButtonAccent(_btnSearch);
            _btnSearch.Click += OnSearchClick;

            // Row 1
            layout.Controls.Add(lblViewSet, 0, 0);
            layout.Controls.Add(_cmbViewSheetSet, 1, 0);
            layout.Controls.Add(_btnSaveVSSet, 2, 0);

            // Row 2
            layout.Controls.Add(lblSearch, 0, 1);
            layout.Controls.Add(_txtSearch, 1, 1);
            layout.SetColumnSpan(_txtSearch, 2);
            layout.Controls.Add(_btnSearch, 4, 1);

            _filterPanel.Controls.Add(layout);
        }

        private void BuildSaveVSSetButton()
        {
            // Create context menu for dropdown
            _saveVSSetMenu = new ContextMenuStrip();
            _saveVSSetMenu.Items.Add("New Set", null, OnNewSetClick);
            _saveVSSetMenu.Items.Add("Add to Existing", null, OnAddToExistingClick);
            _saveVSSetMenu.Items.Add(new ToolStripSeparator());
            _saveVSSetMenu.Items.Add("Delete Set", null, OnDeleteSetClick);

            // Style the menu
            _saveVSSetMenu.BackColor = UITheme.Colorx.Panel;
            _saveVSSetMenu.ForeColor = UITheme.Colorx.Text;
            _saveVSSetMenu.Font = UITheme.Fonts.Body;

            // Create the button
            _btnSaveVSSet = new Button
            {
                Text = "SAVE V/S SET ▼",
                Width = 140,
                Height = UITheme.Metrics.ButtonH,
                Margin = new Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonNeutral(_btnSaveVSSet);

            // Show dropdown on click
            _btnSaveVSSet.Click += (s, e) =>
            {
                _saveVSSetMenu.Show(_btnSaveVSSet, new Point(0, _btnSaveVSSet.Height));
            };
        }

        private void OnNewSetClick(object sender, EventArgs e)
        {
            // Get selected sheets
            var selectedSheets = _allSheets.Where(s => s.IsSelected).ToList();

            if (!selectedSheets.Any())
            {
                ThemedMessageBox.ShowWarning("New View/Sheet Set",
                    "Please select at least one sheet to create a View/Sheet Set.");
                return;
            }

            // Prompt for name
            var setName = ShowInputDialog("New View/Sheet Set",
                "Enter a name for the new View/Sheet Set:",
                $"Sheet Set {DateTime.Now:yyyyMMdd_HHmm}");

            if (string.IsNullOrWhiteSpace(setName))
                return;

            // Check if name already exists
            if (_sheetCollector.ViewSheetSetExists(setName))
            {
                ThemedMessageBox.ShowWarning("Name Already Exists",
                    $"A View/Sheet Set named '{setName}' already exists.\nPlease choose a different name.");
                return;
            }

            // Create the set
            var result = _sheetCollector.CreateViewSheetSet(setName, selectedSheets);

            if (result != null)
            {
                ThemedMessageBox.ShowInfo("Success",
                    $"View/Sheet Set '{setName}' created with {selectedSheets.Count} sheets.");

                // Refresh the dropdown and select the new set
                RefreshViewSheetSetDropdown();
                SelectViewSheetSet(setName);
            }
            else
            {
                ThemedMessageBox.ShowError("Error",
                    $"Failed to create View/Sheet Set '{setName}'.\nSee log for details.");
            }
        }

        private void OnAddToExistingClick(object sender, EventArgs e)
        {
            // Get selected sheets
            var selectedSheets = _allSheets.Where(s => s.IsSelected).ToList();

            if (!selectedSheets.Any())
            {
                ThemedMessageBox.ShowWarning("Add to View/Sheet Set",
                    "Please select at least one sheet to add to a View/Sheet Set.");
                return;
            }

            // Get list of existing sets
            var existingSets = _sheetCollector.GetExistingViewSheetSetNames();

            if (!existingSets.Any())
            {
                ThemedMessageBox.ShowWarning("No View/Sheet Sets",
                    "There are no existing View/Sheet Sets to add to.\nUse 'New Set' to create one first.");
                return;
            }

            // Show selection dialog
            var selectedSet = ShowSelectionDialog("Add to View/Sheet Set",
                "Select a View/Sheet Set to add the selected sheets to:",
                existingSets);

            if (string.IsNullOrWhiteSpace(selectedSet))
                return;

            // Add sheets to the set
            var success = _sheetCollector.AddToViewSheetSet(selectedSet, selectedSheets);

            if (success)
            {
                ThemedMessageBox.ShowInfo("Success",
                    $"Added {selectedSheets.Count} sheets to View/Sheet Set '{selectedSet}'.");

                // Refresh if currently viewing that set
                if (_cmbViewSheetSet.SelectedItem?.ToString() == selectedSet)
                {
                    OnViewSheetSetChanged(null, EventArgs.Empty);
                }
            }
            else
            {
                ThemedMessageBox.ShowError("Error",
                    $"Failed to add sheets to View/Sheet Set '{selectedSet}'.\nSee log for details.");
            }
        }

        private void OnDeleteSetClick(object sender, EventArgs e)
        {
            // Get list of existing sets
            var existingSets = _sheetCollector.GetExistingViewSheetSetNames();

            if (!existingSets.Any())
            {
                ThemedMessageBox.ShowWarning("No View/Sheet Sets",
                    "There are no View/Sheet Sets to delete.");
                return;
            }

            // Show selection dialog
            var selectedSet = ShowSelectionDialog("Delete View/Sheet Set",
                "Select a View/Sheet Set to delete:",
                existingSets);

            if (string.IsNullOrWhiteSpace(selectedSet))
                return;

            // Confirm deletion
            if (!ThemedMessageBox.Confirm("Confirm Delete",
                $"Are you sure you want to delete View/Sheet Set '{selectedSet}'?\n\nThis cannot be undone."))
            {
                return;
            }

            // Delete the set
            var success = _sheetCollector.DeleteViewSheetSet(selectedSet);

            if (success)
            {
                ThemedMessageBox.ShowInfo("Success",
                    $"View/Sheet Set '{selectedSet}' has been deleted.");

                // Refresh dropdown
                RefreshViewSheetSetDropdown();

                // If we were viewing the deleted set, switch to "All"
                if (_cmbViewSheetSet.SelectedItem?.ToString() == selectedSet)
                {
                    _cmbViewSheetSet.SelectedIndex = 0;
                }
            }
            else
            {
                ThemedMessageBox.ShowError("Error",
                    $"Failed to delete View/Sheet Set '{selectedSet}'.\nSee log for details.");
            }
        }

        private void RefreshViewSheetSetDropdown()
        {
            var currentSelection = _cmbViewSheetSet.SelectedItem?.ToString();

            _cmbViewSheetSet.Items.Clear();
            var viewSets = _sheetCollector.GetViewSheetSets();
            foreach (var viewSet in viewSets)
            {
                _cmbViewSheetSet.Items.Add(viewSet);
            }

            // Try to restore selection
            if (!string.IsNullOrEmpty(currentSelection) && _cmbViewSheetSet.Items.Contains(currentSelection))
            {
                _cmbViewSheetSet.SelectedItem = currentSelection;
            }
            else if (_cmbViewSheetSet.Items.Count > 0)
            {
                _cmbViewSheetSet.SelectedIndex = 0;
            }
        }

        private void SelectViewSheetSet(string setName)
        {
            for (int i = 0; i < _cmbViewSheetSet.Items.Count; i++)
            {
                if (_cmbViewSheetSet.Items[i].ToString() == setName)
                {
                    _cmbViewSheetSet.SelectedIndex = i;
                    return;
                }
            }
        }

        /// <summary>
        /// Show a simple input dialog
        /// </summary>
        private string ShowInputDialog(string title, string prompt, string defaultValue = "")
        {
            using (var form = new Form())
            {
                form.Text = title;
                form.Size = new Size(450, 180);
                form.StartPosition = FormStartPosition.CenterParent;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.BackColor = UITheme.Colorx.Paper;

                var lblPrompt = new Label
                {
                    Text = prompt,
                    Location = new Point(20, 20),
                    Size = new Size(400, 25),
                    Font = UITheme.Fonts.Body
                };

                var txtInput = new TextBox
                {
                    Text = defaultValue,
                    Location = new Point(20, 50),
                    Size = new Size(390, 25),
                    Font = UITheme.Fonts.Body
                };

                var btnOk = new Button
                {
                    Text = "OK",
                    DialogResult = DialogResult.OK,
                    Location = new Point(230, 95),
                    Size = new Size(85, UITheme.Metrics.ButtonH)
                };
                UITheme.StyleButtonPrimary(btnOk);

                var btnCancel = new Button
                {
                    Text = "CANCEL",
                    DialogResult = DialogResult.Cancel,
                    Location = new Point(325, 95),
                    Size = new Size(85, UITheme.Metrics.ButtonH)
                };
                UITheme.StyleButtonDanger(btnCancel);

                form.Controls.AddRange(new Control[] { lblPrompt, txtInput, btnOk, btnCancel });
                form.AcceptButton = btnOk;
                form.CancelButton = btnCancel;

                if (form.ShowDialog() == DialogResult.OK)
                {
                    return txtInput.Text.Trim();
                }

                return null;
            }
        }

        /// <summary>
        /// Show a selection dialog with a list of options
        /// </summary>
        private string ShowSelectionDialog(string title, string prompt, List<string> options)
        {
            using (var form = new Form())
            {
                form.Text = title;
                form.Size = new Size(450, 250);
                form.StartPosition = FormStartPosition.CenterParent;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.BackColor = UITheme.Colorx.Paper;

                var lblPrompt = new Label
                {
                    Text = prompt,
                    Location = new Point(20, 20),
                    Size = new Size(400, 25),
                    Font = UITheme.Fonts.Body
                };

                var listBox = new ListBox
                {
                    Location = new Point(20, 50),
                    Size = new Size(390, 100),
                    Font = UITheme.Fonts.Body
                };

                foreach (var option in options)
                {
                    listBox.Items.Add(option);
                }

                if (listBox.Items.Count > 0)
                    listBox.SelectedIndex = 0;

                var btnOk = new Button
                {
                    Text = "OK",
                    DialogResult = DialogResult.OK,
                    Location = new Point(230, 165),
                    Size = new Size(85, UITheme.Metrics.ButtonH)
                };
                UITheme.StyleButtonPrimary(btnOk);

                var btnCancel = new Button
                {
                    Text = "CANCEL",
                    DialogResult = DialogResult.Cancel,
                    Location = new Point(325, 165),
                    Size = new Size(85, UITheme.Metrics.ButtonH)
                };
                UITheme.StyleButtonDanger(btnCancel);

                form.Controls.AddRange(new Control[] { lblPrompt, listBox, btnOk, btnCancel });
                form.AcceptButton = btnOk;
                form.CancelButton = btnCancel;

                // Double-click to select
                listBox.DoubleClick += (s, e) =>
                {
                    if (listBox.SelectedItem != null)
                    {
                        form.DialogResult = DialogResult.OK;
                        form.Close();
                    }
                };

                if (form.ShowDialog() == DialogResult.OK && listBox.SelectedItem != null)
                {
                    return listBox.SelectedItem.ToString();
                }

                return null;
            }
        }

        private void BuildSheetGrid()
        {
            _gridSheets = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true,
                ReadOnly = false,
                BorderStyle = BorderStyle.FixedSingle
            };

            // Checkbox column
            var colSelect = new DataGridViewCheckBoxColumn
            {
                Name = "colSelect",
                HeaderText = "Select",
                Width = 60,
                ReadOnly = false
            };

            // Sheet Number column
            var colSheetNumber = new DataGridViewTextBoxColumn
            {
                Name = "colSheetNumber",
                HeaderText = "Sheet Number",
                Width = 120,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.Automatic
            };

            // Sheet Name column
            var colSheetName = new DataGridViewTextBoxColumn
            {
                Name = "colSheetName",
                HeaderText = "Sheet Name",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.Automatic
            };

            // Revision column
            var colRevision = new DataGridViewTextBoxColumn
            {
                Name = "colRevision",
                HeaderText = "Revision",
                Width = 80,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.Automatic
            };

            // Size column
            var colSize = new DataGridViewTextBoxColumn
            {
                Name = "colSize",
                HeaderText = "Size",
                Width = 100,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.Automatic
            };

            _gridSheets.Columns.AddRange(new DataGridViewColumn[]
            {
                colSelect, colSheetNumber, colSheetName, colRevision, colSize
            });

            // Enable multi-column sorting
            _gridSheets.ColumnHeaderMouseClick += OnColumnHeaderClick;
            _gridSheets.CellValueChanged += OnCellValueChanged;
            _gridSheets.CurrentCellDirtyStateChanged += OnCellDirtyStateChanged;

            UITheme.ApplyGridTheme(_gridSheets);
        }

        private void BuildStatusPanel()
        {
            _statusPanel = new WinForms.Panel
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

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); // Status label
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));     // Select All
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));     // Deselect All

            _lblStatus = new Label
            {
                Text = "0 sheets selected. Total: 0",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = UITheme.Fonts.H2,
                ForeColor = UITheme.Colorx.PrimaryLime
            };

            _btnSelectAll = new Button
            {
                Text = "SELECT ALL",
                Width = 120,
                Height = UITheme.Metrics.ButtonH,
                Margin = new Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonNeutral(_btnSelectAll);
            _btnSelectAll.Click += OnSelectAllClick;

            _btnDeselectAll = new Button
            {
                Text = "DESELECT ALL",
                Width = 120,
                Height = UITheme.Metrics.ButtonH,
                Margin = new Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonNeutral(_btnDeselectAll);
            _btnDeselectAll.Click += OnDeselectAllClick;

            layout.Controls.Add(_lblStatus, 0, 0);
            layout.Controls.Add(_btnSelectAll, 1, 0);
            layout.Controls.Add(_btnDeselectAll, 2, 0);

            _statusPanel.Controls.Add(layout);
        }

        private void LoadSheets()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                // Load View/Sheet Sets
                var viewSets = _sheetCollector.GetViewSheetSets();
                _cmbViewSheetSet.Items.Clear();
                foreach (var viewSet in viewSets)
                {
                    _cmbViewSheetSet.Items.Add(viewSet);
                }

                if (_cmbViewSheetSet.Items.Count > 0)
                {
                    _cmbViewSheetSet.SelectedIndex = 0; // Select "All"
                }

                // Load all sheets
                _allSheets = _sheetCollector.GetAllSheets();
                _config.AllSheets = _allSheets;

                // Initial filter (show all)
                _filteredSheets = new List<SheetInfo>(_allSheets);

                RefreshGrid();
                UpdateStatus();
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Failed to load sheets", ex);
                MessageBox.Show($"Error loading sheets: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void RefreshGrid()
        {
            _gridSheets.Rows.Clear();

            foreach (var sheet in _filteredSheets)
            {
                var row = new DataGridViewRow();
                row.CreateCells(_gridSheets);
                row.Tag = sheet;

                row.Cells[0].Value = sheet.IsSelected;
                row.Cells[1].Value = sheet.SheetNumber;
                row.Cells[2].Value = sheet.SheetName;
                row.Cells[3].Value = sheet.Revision;
                row.Cells[4].Value = sheet.Size;

                _gridSheets.Rows.Add(row);
            }
        }

        private void UpdateStatus()
        {
            var selectedCount = _allSheets.Count(s => s.IsSelected);
            var totalCount = _allSheets.Count;
            _lblStatus.Text = $"{selectedCount} sheets selected. Total: {totalCount}";
        }

        private void OnViewSheetSetChanged(object sender, EventArgs e)
        {
            if (_cmbViewSheetSet.SelectedItem == null)
                return;

            var viewSetName = _cmbViewSheetSet.SelectedItem.ToString();
            _config.SelectedViewSheetSet = viewSetName;

            if (viewSetName == "All")
            {
                _filteredSheets = new List<SheetInfo>(_allSheets);
            }
            else
            {
                var sheetsInSet = _sheetCollector.GetSheetsInViewSet(viewSetName);
                _filteredSheets = _allSheets.Where(s => sheetsInSet.Any(vs => vs.Id == s.Id)).ToList();
            }

            ApplySearchFilter();
            RefreshGrid();
        }

        private void OnSearchClick(object sender, EventArgs e)
        {
            ApplySearchFilter();
        }

        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                ApplySearchFilter();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void ApplySearchFilter()
        {
            var searchText = _txtSearch.Text.Trim();

            if (string.IsNullOrWhiteSpace(searchText) || searchText == "Search by sheet number or name...")
            {
                // No search - use View/Sheet Set filter only
                var viewSetName = _cmbViewSheetSet.SelectedItem?.ToString() ?? "All";
                if (viewSetName == "All")
                {
                    _filteredSheets = new List<SheetInfo>(_allSheets);
                }
                else
                {
                    var sheetsInSet = _sheetCollector.GetSheetsInViewSet(viewSetName);
                    _filteredSheets = _allSheets.Where(s => sheetsInSet.Any(vs => vs.Id == s.Id)).ToList();
                }
            }
            else
            {
                // Apply search on current filtered set
                var viewSetName = _cmbViewSheetSet.SelectedItem?.ToString() ?? "All";
                List<SheetInfo> baseFilter;

                if (viewSetName == "All")
                {
                    baseFilter = _allSheets;
                }
                else
                {
                    var sheetsInSet = _sheetCollector.GetSheetsInViewSet(viewSetName);
                    baseFilter = _allSheets.Where(s => sheetsInSet.Any(vs => vs.Id == s.Id)).ToList();
                }

                _filteredSheets = _sheetCollector.FilterSheetsBySearch(baseFilter, searchText);
            }

            RefreshGrid();
        }

        private void OnSelectAllClick(object sender, EventArgs e)
        {
            foreach (var sheet in _filteredSheets)
            {
                sheet.IsSelected = true;
            }
            RefreshGrid();
            UpdateStatus();
        }

        private void OnDeselectAllClick(object sender, EventArgs e)
        {
            foreach (var sheet in _filteredSheets)
            {
                sheet.IsSelected = false;
            }
            RefreshGrid();
            UpdateStatus();
        }

        private void OnCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (_gridSheets.IsCurrentCellDirty)
            {
                _gridSheets.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void OnCellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 0) // Check if checkbox column
                return;

            var row = _gridSheets.Rows[e.RowIndex];
            var sheet = row.Tag as SheetInfo;

            if (sheet != null)
            {
                sheet.IsSelected = (bool)row.Cells[0].Value;
                UpdateStatus();
            }
        }

        private void OnColumnHeaderClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex >= 0 || e.ColumnIndex < 1) // Skip checkbox column
                return;

            var column = _gridSheets.Columns[e.ColumnIndex];
            var sortOrder = column.HeaderCell.SortGlyphDirection == SortOrder.Ascending
                ? SortOrder.Descending
                : SortOrder.Ascending;

            SortByColumn(e.ColumnIndex, sortOrder);

            // Update sort glyph
            foreach (DataGridViewColumn col in _gridSheets.Columns)
            {
                col.HeaderCell.SortGlyphDirection = SortOrder.None;
            }
            column.HeaderCell.SortGlyphDirection = sortOrder;
        }

        private void SortByColumn(int columnIndex, SortOrder order)
        {
            switch (columnIndex)
            {
                case 1: // Sheet Number
                    _filteredSheets = order == SortOrder.Ascending
                        ? _filteredSheets.OrderBy(s => s.SheetNumber).ToList()
                        : _filteredSheets.OrderByDescending(s => s.SheetNumber).ToList();
                    break;
                case 2: // Sheet Name
                    _filteredSheets = order == SortOrder.Ascending
                        ? _filteredSheets.OrderBy(s => s.SheetName).ToList()
                        : _filteredSheets.OrderByDescending(s => s.SheetName).ToList();
                    break;
                case 3: // Revision
                    _filteredSheets = order == SortOrder.Ascending
                        ? _filteredSheets.OrderBy(s => s.Revision).ToList()
                        : _filteredSheets.OrderByDescending(s => s.Revision).ToList();
                    break;
                case 4: // Size
                    _filteredSheets = order == SortOrder.Ascending
                        ? _filteredSheets.OrderBy(s => s.Size).ToList()
                        : _filteredSheets.OrderByDescending(s => s.Size).ToList();
                    break;
            }

            RefreshGrid();
        }
    }
}