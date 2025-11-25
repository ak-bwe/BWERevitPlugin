using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BWERevitPlugin.UI;
using RevitDB = Autodesk.Revit.DB;

namespace BWERevitPlugin.Tools.QualityControl
{
    public sealed class SmartIsolationDialog : Form
    {
        private readonly RevitDB.Document _doc;
        private readonly ElementFilterBuilder _filterBuilder;
        private readonly List<FilterCondition> _conditions;

        // Main layout
        private TableLayoutPanel _mainLayout;
        private Panel _conditionsPanel;
        private Panel _previewPanel;
        private Panel _buttonPanel;

        // Condition controls
        private FlowLayoutPanel _conditionsContainer;
        private Button _btnAddCondition;
        private Label _lblPreview;
        private CheckBox _chkShowPreview;

        // Action buttons
        private Button _btnApply;
        private Button _btnReset;
        private Button _btnClose;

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
            _mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                Padding = new Padding(UITheme.Metrics.OuterMargin)
            };

            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 70f)); // Conditions
            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));  // Preview
            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));  // Buttons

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
            _conditionsPanel = new Panel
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

            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // Header
            var header = new Label
            {
                Text = "Filter Conditions",
                Font = UITheme.Fonts.H2,
                ForeColor = UITheme.Colorx.LogoBlack,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 12)
            };

            // Scrollable conditions container
            var scrollPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            _conditionsContainer = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                BackColor = Color.White,
                Padding = new Padding(8)
            };

            scrollPanel.Controls.Add(_conditionsContainer);

            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(scrollPanel, 0, 1);

            _conditionsPanel.Controls.Add(layout);
        }

        private void BuildPreviewPanel()
        {
            _previewPanel = new Panel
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
                Padding = new Padding(12, 8, 12, 8)
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));

            _chkShowPreview = new CheckBox
            {
                Text = "Show element count preview",
                Checked = true,
                AutoSize = true,
                ForeColor = UITheme.Colorx.Text
            };

            _lblPreview = new Label
            {
                Text = "Preview: 0 elements",
                Font = UITheme.Fonts.H2,
                ForeColor = UITheme.Colorx.PrimaryLime,
                Anchor = AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleRight
            };

            _btnAddCondition = new Button
            {
                Text = "ADD CONDITION",
                Width = 140,
                Height = UITheme.Metrics.ButtonH,
                Dock = DockStyle.Right
            };
            UITheme.StyleButtonAccent(_btnAddCondition);

            layout.Controls.Add(_chkShowPreview, 0, 0);
            layout.Controls.Add(_lblPreview, 1, 0);
            layout.Controls.Add(new Panel(), 0, 1); // Spacer
            layout.Controls.Add(_btnAddCondition, 1, 1);

            _previewPanel.Controls.Add(layout);
        }

        private void BuildButtonPanel()
        {
            _buttonPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.Colorx.Panel
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 1,
                ColumnCount = 4,
                Padding = new Padding(12, 10, 12, 10)
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f)); // Spacer
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _btnApply = new Button
            {
                Text = "APPLY ISOLATION",
                Width = 150,
                Height = UITheme.Metrics.ButtonH,
                Margin = new Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonPrimary(_btnApply);

            _btnReset = new Button
            {
                Text = "RESET VIEW",
                Width = 120,
                Height = UITheme.Metrics.ButtonH,
                Margin = new Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonNeutral(_btnReset);

            _btnClose = new Button
            {
                Text = "CLOSE",
                Width = 100,
                Height = UITheme.Metrics.ButtonH,
                Margin = new Padding(8, 0, 0, 0)
            };
            UITheme.StyleButtonDanger(_btnClose);

            layout.Controls.Add(new Panel(), 0, 0); // Spacer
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

        private Panel CreateConditionControl(FilterCondition condition, int index)
        {
            var panel = new Panel
            {
                Width = _conditionsContainer.Width - 50,
                Height = 120,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 0, 0, 8)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 4,
                Padding = new Padding(8)
            };

            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

            // Row 0: Logical operator (if not first condition)
            if (index > 0)
            {
                var lblLogical = new Label { Text = "Logical:", AutoSize = true };
                var cmbLogical = new ComboBox
                {
                    Dock = DockStyle.Top,
                    DropDownStyle = ComboBoxStyle.DropDownList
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
            var lblCategory = new Label { Text = "Category:", AutoSize = true };
            var cmbCategory = CreateCategoryComboBox(condition);

            var lblParameter = new Label { Text = "Parameter:", AutoSize = true };
            var cmbParameter = CreateParameterComboBox(condition);

            layout.Controls.Add(lblCategory, 0, 1);
            layout.Controls.Add(cmbCategory, 1, 1);
            layout.Controls.Add(lblParameter, 2, 1);
            layout.Controls.Add(cmbParameter, 3, 1);

            // Row 2: Operator and Value
            var lblOperator = new Label { Text = "Operator:", AutoSize = true };
            var cmbOperator = CreateOperatorComboBox(condition);

            var lblValue = new Label { Text = "Value:", AutoSize = true };
            var txtValue = CreateValueTextBox(condition);

            layout.Controls.Add(lblOperator, 0, 2);
            layout.Controls.Add(cmbOperator, 1, 2);
            layout.Controls.Add(lblValue, 2, 2);
            layout.Controls.Add(txtValue, 3, 2);

            // Delete button (if not the only condition)
            if (_conditions.Count > 1 || index > 0)
            {
                var btnDelete = new Button
                {
                    Text = "×",
                    Width = 30,
                    Height = 30,
                    ForeColor = Color.Red,
                    Anchor = AnchorStyles.Top | AnchorStyles.Right
                };
                btnDelete.Click += (s, e) => RemoveCondition(panel, condition);
                panel.Controls.Add(btnDelete);
            }

            // Wire category change to update parameters
            cmbCategory.SelectedIndexChanged += (s, e) =>
            {
                if (cmbCategory.SelectedItem is ComboBoxItem<RevitDB.BuiltInCategory> categoryItem)
                {
                    condition.Category = categoryItem.Value;
                    UpdateParameterComboBox(cmbParameter, condition);
                    UpdateOperatorComboBox(cmbOperator, condition);
                    UpdatePreview();
                }
            };

            panel.Controls.Add(layout);

            // Initialize with first category
            if (cmbCategory.Items.Count > 0)
                cmbCategory.SelectedIndex = 0;

            return panel;
        }

        private ComboBox CreateCategoryComboBox(FilterCondition condition)
        {
            var cmb = new ComboBox
            {
                Dock = DockStyle.Top,
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            var categories = _filterBuilder.GetModelCategories();
            foreach (var category in categories)
            {
                var displayName = _filterBuilder.GetCategoryDisplayName(category);
                cmb.Items.Add(new ComboBoxItem<RevitDB.BuiltInCategory>(displayName, category));
            }

            return cmb;
        }

        private ComboBox CreateParameterComboBox(FilterCondition condition)
        {
            var cmb = new ComboBox
            {
                Dock = DockStyle.Top,
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            cmb.SelectedIndexChanged += (s, e) =>
            {
                if (cmb.SelectedItem is ComboBoxItem<ParameterInfo> paramItem)
                {
                    condition.ParameterName = paramItem.Value.Name;
                    condition.ParameterStorageType = paramItem.Value.StorageType;
                    condition.IsTypeParameter = paramItem.Value.IsTypeParameter;
                    UpdatePreview();
                }
            };

            return cmb;
        }

        private void UpdateParameterComboBox(ComboBox cmbParameter, FilterCondition condition)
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

        private ComboBox CreateOperatorComboBox(FilterCondition condition)
        {
            var cmb = new ComboBox
            {
                Dock = DockStyle.Top,
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            cmb.SelectedIndexChanged += (s, e) =>
            {
                if (cmb.SelectedItem is ComboBoxItem<ComparisonOperator> opItem)
                {
                    condition.Operator = opItem.Value;
                    UpdatePreview();
                }
            };

            return cmb;
        }

        private void UpdateOperatorComboBox(ComboBox cmbOperator, FilterCondition condition)
        {
            cmbOperator.Items.Clear();

            var operators = OperatorHelper.GetOperatorsForStorageType(condition.ParameterStorageType);
            foreach (var op in operators)
            {
                var displayName = OperatorHelper.OperatorDisplayNames[op];
                cmbOperator.Items.Add(new ComboBoxItem<ComparisonOperator>(displayName, op));
            }

            if (cmbOperator.Items.Count > 0)
                cmbOperator.SelectedIndex = 0;
        }

        private TextBox CreateValueTextBox(FilterCondition condition)
        {
            var txt = new TextBox
            {
                Dock = DockStyle.Top
            };

            txt.TextChanged += (s, e) =>
            {
                condition.Value = txt.Text;
                UpdatePreview();
            };

            return txt;
        }

        private void RemoveCondition(Panel panel, FilterCondition condition)
        {
            _conditions.Remove(condition);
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