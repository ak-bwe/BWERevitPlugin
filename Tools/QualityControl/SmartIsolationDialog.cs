using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using BWERevitPlugin.UI;
using RevitDB = Autodesk.Revit.DB;
using WinForms = System.Windows.Forms;

namespace BWERevitPlugin.Tools.QualityControl
{
    public sealed class SmartIsolationDialog : WinForms.Form
    {
        private readonly RevitDB.Document _doc;
        private readonly ElementFilterBuilder _filterBuilder;
        private readonly List<FilterCondition> _conditions;

        // Main layout
        private WinForms.TableLayoutPanel _mainLayout;
        private WinForms.Panel _conditionsPanel;
        private WinForms.Panel _previewPanel;
        private WinForms.Panel _buttonPanel;

        // Condition controls
        private WinForms.FlowLayoutPanel _conditionsContainer;
        private WinForms.Button _btnAddCondition;
        private WinForms.Label _lblPreview;
        private WinForms.CheckBox _chkShowPreview;

        // Action buttons
        private WinForms.Button _btnApply;
        private WinForms.Button _btnReset;
        private WinForms.Button _btnClose;

        public SmartIsolationDialog(RevitDB.Document doc)
        {
            _doc = doc ?? throw new ArgumentNullException(nameof(doc));
            _filterBuilder = new ElementFilterBuilder(_doc);
            _conditions = new List<FilterCondition>();

            UITheme.SetupForm(this, "Smart Isolation Tool", new Size(800, 600));
            BuildUI();
            WireEvents();
            AddInitialCondition();
        }

        private void BuildUI()
        {
            // Main layout
            _mainLayout = new WinForms.TableLayoutPanel
            {
                Dock = WinForms.DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                Padding = new WinForms.Padding(UITheme.Metrics.OuterMargin)
            };

            _mainLayout.RowStyles.Add(new WinForms.RowStyle(WinForms.SizeType.Percent, 70f)); // Conditions
            _mainLayout.RowStyles.Add(new WinForms.RowStyle(WinForms.SizeType.Absolute, 80));  // Preview
            _mainLayout.RowStyles.Add(new WinForms.RowStyle(WinForms.SizeType.Absolute, 60));  // Buttons

            Controls.Add(_mainLayout);

            BuildConditionsPanel();
            BuildPreviewPanel();
            BuildButtonPanel();

            _mainLayout.Controls.Add(_conditionsPanel, 0, 0);
            _mainLayout.Controls.Add(_previewPanel, 0, 1);
            _mainLayout.Controls.Add(_buttonPanel, 0, 2);

            UITheme.Apply(this);
        }

        private void BuildConditionsPanel()
        {
            _conditionsPanel = new WinForms.Panel
            {
                Dock = WinForms.DockStyle.Fill,
                BackColor = UITheme.Colorx.Panel,
                BorderStyle = WinForms.BorderStyle.FixedSingle
            };

            var layout = new WinForms.TableLayoutPanel
            {
                Dock = WinForms.DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1,
                Padding = new WinForms.Padding(12)
            };

            layout.RowStyles.Add(new WinForms.RowStyle(WinForms.SizeType.AutoSize));
            layout.RowStyles.Add(new WinForms.RowStyle(WinForms.SizeType.Percent, 100f));

            // Header
            var header = new WinForms.Label
            {
                Text = "Filter Conditions",
                Font = UITheme.Fonts.H2,
                ForeColor = UITheme.Colorx.LogoBlack,
                AutoSize = true,
                Margin = new WinForms.Padding(0, 0, 0, 12)
            };

            // Scrollable conditions container
            var scrollPanel = new WinForms.Panel
            {
                Dock = WinForms.DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.White,
                BorderStyle = WinForms.BorderStyle.FixedSingle
            };

            _conditionsContainer = new WinForms.FlowLayoutPanel
            {
                Dock = WinForms.DockStyle.Top,
                FlowDirection = WinForms.FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                BackColor = Color.White,
                Padding = new WinForms.Padding(8)
            };

            scrollPanel.Controls.Add(_conditionsContainer);

            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(scrollPanel, 0, 1);

            _conditionsPanel.Controls.Add(layout);
        }

        private void BuildPreviewPanel()
        {
            _previewPanel = new WinForms.Panel
            {
                Dock = WinForms.DockStyle.Fill,
                BackColor = UITheme.Colorx.Panel,
                BorderStyle = WinForms.BorderStyle.FixedSingle
            };

            var layout = new WinForms.TableLayoutPanel
            {
                Dock = WinForms.DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 2,
                Padding = new WinForms.Padding(12, 8, 12, 8)
            };

            layout.ColumnStyles.Add(new WinForms.ColumnStyle(WinForms.SizeType.Percent, 70f));
            layout.ColumnStyles.Add(new WinForms.ColumnStyle(WinForms.SizeType.Percent, 30f));

            _chkShowPreview = new WinForms.CheckBox
            {
                Text = "Show element count preview",
                Checked = true,
                AutoSize = true,
                ForeColor = UITheme.Colorx.Text
            };

            _lblPreview = new WinForms.Label
            {
                Text = "Preview: 0 elements",
                Font = UITheme.Fonts.H2,
                ForeColor = UITheme.Colorx.PrimaryLime,
                Anchor = WinForms.AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleRight
            };

            _btnAddCondition = new WinForms.Button
            {
                Text = "ADD CONDITION",
                Width = 140,
                Height = UITheme.Metrics.ButtonH,
                Dock = WinForms.DockStyle.Right
            };
            UITheme.StyleButtonAccent(_btnAddCondition);

            layout.Controls.Add(_chkShowPreview, 0, 0);
            layout.Controls.Add(_lblPreview, 1, 0);
            layout.Controls.Add(new WinForms.Panel(), 0, 1); // Spacer
            layout.Controls.Add(_btnAddCondition, 1, 1);

            _previewPanel.Controls.Add(layout);
        }

        private void BuildButtonPanel()
        {
            _buttonPanel = new WinForms.Panel
            {
                Dock = WinForms.DockStyle.Fill,
                BackColor = UITheme.Colorx.Panel
            };

            var layout = new WinForms.TableLayoutPanel
            {
                Dock = WinForms.DockStyle.Fill,
                RowCount = 1,
                ColumnCount = 4,
                Padding = new WinForms.Padding(12, 10, 12, 10)
            };

            layout.ColumnStyles.Add(new WinForms.ColumnStyle(WinForms.SizeType.Percent, 100f)); // Spacer
            layout.ColumnStyles.Add(new WinForms.ColumnStyle(WinForms.SizeType.AutoSize));
            layout.ColumnStyles.Add(new WinForms.ColumnStyle(WinForms.SizeType.AutoSize));
            layout.ColumnStyles.Add(new WinForms.ColumnStyle(WinForms.SizeType.AutoSize));

            _btnApply = new WinForms.Button
            {
                Text = "APPLY ISOLATION",
                Width = 150,
                Height = UITheme.Metrics.ButtonH,
                Margin = new WinForms.Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonPrimary(_btnApply);

            _btnReset = new WinForms.Button
            {
                Text = "RESET VIEW",
                Width = 120,
                Height = UITheme.Metrics.ButtonH,
                Margin = new WinForms.Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonNeutral(_btnReset);

            _btnClose = new WinForms.Button
            {
                Text = "CLOSE",
                Width = 100,
                Height = UITheme.Metrics.ButtonH,
                Margin = new WinForms.Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonDanger(_btnClose);

            layout.Controls.Add(new WinForms.Panel(), 0, 0); // Spacer
            layout.Controls.Add(_btnApply, 1, 0);
            layout.Controls.Add(_btnReset, 2, 0);
            layout.Controls.Add(_btnClose, 3, 0);

            _buttonPanel.Controls.Add(layout);
        }

        private void WireEvents()
        {
            _btnAddCondition.Click += (s, e) => AddCondition();
            _btnApply.Click += (s, e) => ApplyIsolation();
            _btnReset.Click += (s, e) => ResetView();
            _btnClose.Click += (s, e) => Close();
            _chkShowPreview.CheckedChanged += (s, e) => UpdatePreview();

            // Update preview when form is shown
            Load += (s, e) => UpdatePreview();
        }

        private void AddInitialCondition()
        {
            AddCondition();
        }

        private void AddCondition()
        {
            var condition = new FilterCondition();
            _conditions.Add(condition);

            var conditionControl = CreateConditionControl(condition, _conditions.Count - 1);
            _conditionsContainer.Controls.Add(conditionControl);

            UpdatePreview();
        }

        // 🔧 FIXED: Store references to ComboBoxes so we can update them
        private class ConditionControls
        {
            public WinForms.ComboBox CategoryComboBox { get; set; }
            public WinForms.ComboBox ParameterComboBox { get; set; }
            public WinForms.ComboBox OperatorComboBox { get; set; }
            public WinForms.TextBox ValueTextBox { get; set; }
            public FilterCondition Condition { get; set; }
        }

        private readonly List<ConditionControls> _conditionControls = new List<ConditionControls>();

        private WinForms.Panel CreateConditionControl(FilterCondition condition, int index)
        {
            var panel = new WinForms.Panel
            {
                Width = _conditionsContainer.Width - 50,
                Height = 120,
                BackColor = Color.White,
                BorderStyle = WinForms.BorderStyle.FixedSingle,
                Margin = new WinForms.Padding(0, 0, 0, 8)
            };

            var layout = new WinForms.TableLayoutPanel
            {
                Dock = WinForms.DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 4,
                Padding = new WinForms.Padding(8)
            };

            layout.RowStyles.Add(new WinForms.RowStyle(WinForms.SizeType.AutoSize));
            layout.RowStyles.Add(new WinForms.RowStyle(WinForms.SizeType.AutoSize));
            layout.RowStyles.Add(new WinForms.RowStyle(WinForms.SizeType.AutoSize));

            layout.ColumnStyles.Add(new WinForms.ColumnStyle(WinForms.SizeType.Percent, 25f));
            layout.ColumnStyles.Add(new WinForms.ColumnStyle(WinForms.SizeType.Percent, 25f));
            layout.ColumnStyles.Add(new WinForms.ColumnStyle(WinForms.SizeType.Percent, 25f));
            layout.ColumnStyles.Add(new WinForms.ColumnStyle(WinForms.SizeType.Percent, 25f));

            // 🔧 FIXED: Create controls and store references
            var controls = new ConditionControls
            {
                Condition = condition,
                CategoryComboBox = CreateCategoryComboBox(condition),
                ParameterComboBox = CreateParameterComboBox(condition),
                OperatorComboBox = CreateOperatorComboBox(condition),
                ValueTextBox = CreateValueTextBox(condition)
            };

            _conditionControls.Add(controls);

            // Row 0: Logical operator (if not first condition)
            if (index > 0)
            {
                var lblLogical = new WinForms.Label { Text = "Logical:", AutoSize = true };
                var cmbLogical = new WinForms.ComboBox
                {
                    Dock = WinForms.DockStyle.Top,
                    DropDownStyle = WinForms.ComboBoxStyle.DropDownList
                };
                cmbLogical.Items.AddRange(new[] { "AND", "OR" });
                cmbLogical.SelectedIndex = 0;
                cmbLogical.SelectedIndexChanged += (s, e) =>
                {
                    condition.LogicalOperator = cmbLogical.SelectedIndex == 0 ? LogicalOperator.And : LogicalOperator.Or;
                    UpdatePreview();
                };

                layout.Controls.Add(lblLogical, 0, 0);
                layout.Controls.Add(cmbLogical, 1, 0);
            }

            // Row 1: Category and Parameter
            var lblCategory = new WinForms.Label { Text = "Category:", AutoSize = true };
            var lblParameter = new WinForms.Label { Text = "Parameter:", AutoSize = true };

            layout.Controls.Add(lblCategory, 0, 1);
            layout.Controls.Add(controls.CategoryComboBox, 1, 1);
            layout.Controls.Add(lblParameter, 2, 1);
            layout.Controls.Add(controls.ParameterComboBox, 3, 1);

            // Row 2: Operator and Value
            var lblOperator = new WinForms.Label { Text = "Operator:", AutoSize = true };
            var lblValue = new WinForms.Label { Text = "Value:", AutoSize = true };

            layout.Controls.Add(lblOperator, 0, 2);
            layout.Controls.Add(controls.OperatorComboBox, 1, 2);
            layout.Controls.Add(lblValue, 2, 2);
            layout.Controls.Add(controls.ValueTextBox, 3, 2);

            // Delete button (if not the only condition)
            if (_conditions.Count > 1 || index > 0)
            {
                var btnDelete = new WinForms.Button
                {
                    Text = "×",
                    Width = 30,
                    Height = 30,
                    ForeColor = Color.Red,
                    Anchor = WinForms.AnchorStyles.Top | WinForms.AnchorStyles.Right
                };
                btnDelete.Click += (s, e) => RemoveCondition(panel, condition, controls);
                panel.Controls.Add(btnDelete);
            }

            // 🔧 FIXED: Wire events with proper operator updating
            controls.CategoryComboBox.SelectedIndexChanged += (s, e) =>
            {
                if (controls.CategoryComboBox.SelectedItem is ComboBoxItem<RevitDB.BuiltInCategory> categoryItem)
                {
                    condition.Category = categoryItem.Value;
                    UpdateParameterComboBox(controls.ParameterComboBox, condition);

                    // Reset parameter selection which will trigger parameter change event
                    if (controls.ParameterComboBox.Items.Count > 0)
                    {
                        controls.ParameterComboBox.SelectedIndex = 0;
                    }

                    UpdatePreview();
                }
            };

            controls.ParameterComboBox.SelectedIndexChanged += (s, e) =>
            {
                if (controls.ParameterComboBox.SelectedItem is ComboBoxItem<ParameterInfo> paramItem)
                {
                    condition.ParameterName = paramItem.Value.Name;
                    condition.ParameterStorageType = paramItem.Value.StorageType;
                    condition.IsTypeParameter = paramItem.Value.IsTypeParameter;

                    // 🔧 CRITICAL FIX: Update operators when parameter changes
                    System.Diagnostics.Debug.WriteLine($"Parameter changed to: {paramItem.Value.Name} (Type: {paramItem.Value.StorageType})");
                    UpdateOperatorComboBox(controls.OperatorComboBox, condition);

                    // Set default operator
                    if (controls.OperatorComboBox.Items.Count > 0)
                        controls.OperatorComboBox.SelectedIndex = 0;

                    UpdatePreview();
                }
            };

            panel.Controls.Add(layout);

            // Initialize with first category
            if (controls.CategoryComboBox.Items.Count > 0)
            {
                controls.CategoryComboBox.SelectedIndex = 0;
            }

            return panel;
        }

        private WinForms.ComboBox CreateCategoryComboBox(FilterCondition condition)
        {
            var cmb = new WinForms.ComboBox
            {
                Dock = WinForms.DockStyle.Top,
                DropDownStyle = WinForms.ComboBoxStyle.DropDownList
            };

            var categories = _filterBuilder.GetModelCategories();
            foreach (var category in categories)
            {
                var displayName = _filterBuilder.GetCategoryDisplayName(category);
                cmb.Items.Add(new ComboBoxItem<RevitDB.BuiltInCategory>(displayName, category));
            }

            return cmb;
        }

        private WinForms.ComboBox CreateParameterComboBox(FilterCondition condition)
        {
            var cmb = new WinForms.ComboBox
            {
                Dock = WinForms.DockStyle.Top,
                DropDownStyle = WinForms.ComboBoxStyle.DropDownList
            };

            // Note: SelectedIndexChanged event is wired in CreateConditionControl

            return cmb;
        }

        private void UpdateParameterComboBox(WinForms.ComboBox cmbParameter, FilterCondition condition)
        {
            cmbParameter.Items.Clear();

            var parameters = _filterBuilder.GetParametersForCategory(condition.Category);
            foreach (var param in parameters)
            {
                cmbParameter.Items.Add(new ComboBoxItem<ParameterInfo>(param.DisplayName, param));
            }

            if (cmbParameter.Items.Count > 0)
                cmbParameter.SelectedIndex = 0;
        }

        private WinForms.ComboBox CreateOperatorComboBox(FilterCondition condition)
        {
            var cmb = new WinForms.ComboBox
            {
                Dock = WinForms.DockStyle.Top,
                DropDownStyle = WinForms.ComboBoxStyle.DropDownList
            };

            cmb.SelectedIndexChanged += (s, e) =>
            {
                if (cmb.SelectedItem is ComboBoxItem<ComparisonOperator> opItem)
                {
                    condition.Operator = opItem.Value;
                    System.Diagnostics.Debug.WriteLine($"Selected operator: {opItem.Value} for parameter type: {condition.ParameterStorageType}");
                    UpdatePreview();
                }
            };

            return cmb;
        }

        private void UpdateOperatorComboBox(WinForms.ComboBox cmbOperator, FilterCondition condition)
        {
            cmbOperator.Items.Clear();

            var operators = OperatorHelper.GetOperatorsForStorageType(condition.ParameterStorageType);

            System.Diagnostics.Debug.WriteLine($"Loading operators for {condition.ParameterStorageType}: {string.Join(", ", operators)}");

            foreach (var op in operators)
            {
                var displayName = OperatorHelper.OperatorDisplayNames[op];
                cmbOperator.Items.Add(new ComboBoxItem<ComparisonOperator>(displayName, op));
            }

            if (cmbOperator.Items.Count > 0)
                cmbOperator.SelectedIndex = 0;
        }

        private WinForms.TextBox CreateValueTextBox(FilterCondition condition)
        {
            var txt = new WinForms.TextBox
            {
                Dock = WinForms.DockStyle.Top
            };

            txt.TextChanged += (s, e) =>
            {
                condition.Value = txt.Text;
                UpdatePreview();
            };

            return txt;
        }

        private void RemoveCondition(WinForms.Panel panel, FilterCondition condition, ConditionControls controls)
        {
            _conditions.Remove(condition);
            _conditionControls.Remove(controls);
            _conditionsContainer.Controls.Remove(panel);
            panel.Dispose();
            UpdatePreview();
        }

        private void UpdatePreview()
        {
            if (!_chkShowPreview.Checked)
            {
                _lblPreview.Text = "Preview disabled";
                return;
            }

            try
            {
                var validConditions = _conditions.Where(c =>
                    !string.IsNullOrEmpty(c.ParameterName) &&
                    !string.IsNullOrEmpty(c.Value)).ToList();

                var count = _filterBuilder.PreviewElementCount(validConditions);
                _lblPreview.Text = $"Preview: {count} elements";
                _lblPreview.ForeColor = count > 0 ? UITheme.Colorx.Success : UITheme.Colorx.TextSecondary;
            }
            catch (Exception ex)
            {
                _lblPreview.Text = "Preview error";
                _lblPreview.ForeColor = UITheme.Colorx.Error;
                System.Diagnostics.Debug.WriteLine($"Preview error: {ex.Message}");
            }
        }

        private void ApplyIsolation()
        {
            try
            {
                var validConditions = _conditions.Where(c =>
                    !string.IsNullOrEmpty(c.ParameterName)).ToList();

                if (!validConditions.Any())
                {
                    ThemedMessageBox.ShowWarning("Smart Isolation", "Please add at least one valid condition.");
                    return;
                }

                var matchingElements = _filterBuilder.ExecuteFilter(validConditions);

                if (!matchingElements.Any())
                {
                    ThemedMessageBox.ShowInfo("Smart Isolation", "No elements match the specified conditions.");
                    return;
                }

                using (var trans = new RevitDB.Transaction(_doc, "Smart Isolation"))
                {
                    trans.Start();
                    _doc.ActiveView.IsolateElementsTemporary(matchingElements);
                    trans.Commit();
                }

                ThemedMessageBox.ShowInfo("Smart Isolation",
                    $"Successfully isolated {matchingElements.Count} elements in the current view.");

            }
            catch (Exception ex)
            {
                ThemedMessageBox.ShowError("Smart Isolation Error",
                    $"Failed to apply isolation:\n\n{ex.Message}");
            }
        }

        private void ResetView()
        {
            try
            {
                using (var trans = new RevitDB.Transaction(_doc, "Reset Isolation"))
                {
                    trans.Start();
                    _doc.ActiveView.DisableTemporaryViewMode(RevitDB.TemporaryViewMode.TemporaryHideIsolate);
                    trans.Commit();
                }

                ThemedMessageBox.ShowInfo("Smart Isolation", "View isolation has been reset.");
            }
            catch (Exception ex)
            {
                ThemedMessageBox.ShowError("Reset Error",
                    $"Failed to reset view:\n\n{ex.Message}");
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.ClientSize = new System.Drawing.Size(581, 475);
            this.Name = "SmartIsolationDialog";
            this.ResumeLayout(false);
        }
    }

    /// <summary>
    /// Helper class for ComboBox items with values
    /// </summary>
    public class ComboBoxItem<T>
    {
        public string Text { get; }
        public T Value { get; }

        public ComboBoxItem(string text, T value)
        {
            Text = text;
            Value = value;
        }

        public override string ToString() => Text;
    }
}