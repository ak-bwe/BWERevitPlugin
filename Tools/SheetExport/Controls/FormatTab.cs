using System;
using System.Drawing;
using System.Windows.Forms;
using BWERevitPlugin.UI;
using BWERevitPlugin.Tools.SheetExport.Models;

// Namespace aliases to resolve conflicts between Revit and WinForms
using WinForms = System.Windows.Forms;

namespace BWERevitPlugin.Tools.SheetExport.Controls
{
    /// <summary>
    /// Tab 2: Format Settings for PDF and DWG export
    /// </summary>
    public class FormatTab : WinForms.UserControl
    {
        private readonly SheetExportConfig _config;

        // UI Controls
        private TableLayoutPanel _mainLayout;
        private WinForms.Panel _formatSelectionPanel;
        private CheckBox _chkExportPdf;
        private CheckBox _chkExportDwg;
        private TabControl _tabFormatSettings;
        private TabPage _tabPdf;
        private TabPage _tabDwg;

        // PDF Controls
        private GroupBox _grpPaperPlacement;
        private RadioButton _rdPdfCenter;
        private RadioButton _rdPdfOffset;
        private NumericUpDown _numPdfOffsetX;
        private NumericUpDown _numPdfOffsetY;

        private GroupBox _grpZoom;
        private RadioButton _rdZoomFit;
        private RadioButton _rdZoomCustom;
        private NumericUpDown _numZoomPercent;

        private GroupBox _grpHiddenLine;
        private RadioButton _rdVector;
        private RadioButton _rdRaster;
        private ComboBox _cmbRasterQuality;

        private ComboBox _cmbColors;
        private CheckBox _chkPdfLayers;
        private WinForms.Panel _pdfOptionsPanel;

        // DWG Controls
        private ComboBox _cmbDwgVersion;
        private RadioButton _rdDwgCurrentView;
        private RadioButton _rdDwgAllViews;
        private ComboBox _cmbCoordinateBase;
        private ComboBox _cmbUnits;
        private CheckBox _chkLineWeights;
        private CheckBox _chkObjectData;

        public FormatTab(SheetExportConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));

            InitializeComponent();
            LoadSettings();
        }

        private void InitializeComponent()
        {
            _mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1,
                Padding = new Padding(UITheme.Metrics.OuterMargin)
            };

            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Controls.Add(_mainLayout);

            BuildFormatSelectionPanel();
            BuildFormatSettingsTabs();

            _mainLayout.Controls.Add(_formatSelectionPanel, 0, 0);
            _mainLayout.Controls.Add(_tabFormatSettings, 0, 1);

            UITheme.ApplyTheme(this);
        }

        private void BuildFormatSelectionPanel()
        {
            _formatSelectionPanel = new WinForms.Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.Colorx.Panel,
                BorderStyle = BorderStyle.FixedSingle
            };

            var layout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(20),
                WrapContents = false
            };

            _chkExportPdf = new CheckBox
            {
                Text = "Export PDF",
                Checked = true,
                Font = UITheme.Fonts.H2,
                AutoSize = true,
                Margin = new Padding(0, 5, 40, 0)
            };
            _chkExportPdf.CheckedChanged += OnFormatCheckChanged;

            _chkExportDwg = new CheckBox
            {
                Text = "Export DWG",
                Checked = false,
                Font = UITheme.Fonts.H2,
                AutoSize = true,
                Margin = new Padding(0, 5, 0, 0)
            };
            _chkExportDwg.CheckedChanged += OnFormatCheckChanged;

            layout.Controls.Add(_chkExportPdf);
            layout.Controls.Add(_chkExportDwg);

            _formatSelectionPanel.Controls.Add(layout);
        }

        private void BuildFormatSettingsTabs()
        {
            _tabFormatSettings = new TabControl
            {
                Dock = DockStyle.Fill
            };

            _tabPdf = new TabPage("PDF Settings");
            _tabDwg = new TabPage("DWG Settings");

            BuildPdfSettings();
            BuildDwgSettings();

            _tabFormatSettings.TabPages.Add(_tabPdf);
            _tabFormatSettings.TabPages.Add(_tabDwg);
        }

        /// <summary>
        /// PDF tab using TableLayoutPanel for predictable layout
        /// </summary>
        private void BuildPdfSettings()
        {
            // Scroll host
            var scroll = new WinForms.Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true
            };

            // Content wrapper
            var contentHost = new WinForms.Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(20)
            };

            // TableLayoutPanel for vertical stacking
            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 0
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            // Helper to add a row
            void AddRow(Control ctrl)
            {
                ctrl.Margin = new Padding(0, 0, 0, 12);
                ctrl.Dock = DockStyle.Top;

                table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                table.Controls.Add(ctrl, 0, table.RowCount);
                table.RowCount += 1;
            }

            // -----------------------
            // Paper Placement Group
            // -----------------------
            _grpPaperPlacement = new GroupBox
            {
                Text = "Paper Placement",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top
            };

            var ppLayout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10),
                WrapContents = true
            };

            _rdPdfCenter = new RadioButton
            {
                Text = "Center",
                Checked = true,
                AutoSize = true
            };

            _rdPdfOffset = new RadioButton
            {
                Text = "Offset (mm):",
                AutoSize = true,
                Margin = new Padding(20, 0, 5, 0)
            };

            // FIX: Add X: and Y: labels like ProSheets
            var lblX = new Label
            {
                Text = "X:",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(5, 4, 2, 0)
            };

            _numPdfOffsetX = new NumericUpDown
            {
                Width = 60,
                Value = 0,
                Maximum = 100,
                Enabled = false
            };

            var lblY = new Label
            {
                Text = "Y:",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(10, 4, 2, 0)
            };

            _numPdfOffsetY = new NumericUpDown
            {
                Width = 60,
                Value = 0,
                Maximum = 100,
                Enabled = false
            };

            _rdPdfOffset.CheckedChanged += (s, e) =>
            {
                _numPdfOffsetX.Enabled = _rdPdfOffset.Checked;
                _numPdfOffsetY.Enabled = _rdPdfOffset.Checked;
            };

            // FIX: Include X: and Y: labels
            ppLayout.Controls.AddRange(new Control[] { _rdPdfCenter, _rdPdfOffset, lblX, _numPdfOffsetX, lblY, _numPdfOffsetY });
            _grpPaperPlacement.Controls.Add(ppLayout);

            AddRow(_grpPaperPlacement);

            // -----------------------
            // Zoom Group
            // -----------------------
            _grpZoom = new GroupBox
            {
                Text = "Zoom",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                Margin = new Padding(0, 0, 0, 12)
            };

            var zLayout = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10),
                WrapContents = true
            };

            _rdZoomFit = new RadioButton
            {
                Text = "Fit to Page",
                Checked = true,
                AutoSize = true
            };

            _rdZoomCustom = new RadioButton
            {
                Text = "Custom:",
                AutoSize = true,
                Margin = new Padding(20, 0, 5, 0)
            };

            _numZoomPercent = new NumericUpDown
            {
                Width = 80,
                Value = 100,
                Minimum = 10,
                Maximum = 1000,
                Enabled = false
            };

            var lblPercent = new Label
            {
                Text = "%",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _rdZoomCustom.CheckedChanged += (s, e) => _numZoomPercent.Enabled = _rdZoomCustom.Checked;

            zLayout.Controls.AddRange(new Control[] { _rdZoomFit, _rdZoomCustom, _numZoomPercent, lblPercent });
            _grpZoom.Controls.Add(zLayout);

            AddRow(_grpZoom);

            // -----------------------
            // Hidden Line Processing
            // FIX: Both radio buttons must be direct children of the same container
            // -----------------------
            _grpHiddenLine = new GroupBox
            {
                Text = "Hidden Line Views",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top
            };

            var hlLayout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                Padding = new Padding(10),
                WrapContents = false
            };

            _rdVector = new RadioButton
            {
                Text = "Vector Processing (recommended)",
                Checked = true,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 5)
            };

            // FIX: Raster radio must be direct child of hlLayout, not nested in another panel
            _rdRaster = new RadioButton
            {
                Text = "Raster Processing",
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 5)
            };

            // Quality dropdown in a separate row below Raster
            var qualityRow = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(20, 0, 0, 0) // Indent to align under Raster
            };

            var lblQuality = new Label
            {
                Text = "Quality:",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 4, 5, 0)
            };

            _cmbRasterQuality = new ComboBox
            {
                Width = 120,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Enabled = false
            };
            _cmbRasterQuality.Items.AddRange(new[] { "Low", "Medium", "High" });
            _cmbRasterQuality.SelectedIndex = 0;

            // Wire up radio buttons to update quality dropdown
            _rdRaster.CheckedChanged += (s, e) => _cmbRasterQuality.Enabled = _rdRaster.Checked;

            qualityRow.Controls.AddRange(new Control[] { lblQuality, _cmbRasterQuality });

            // Add controls in order - both radios are direct children of hlLayout
            hlLayout.Controls.Add(_rdVector);
            hlLayout.Controls.Add(_rdRaster);
            hlLayout.Controls.Add(qualityRow);
            _grpHiddenLine.Controls.Add(hlLayout);

            AddRow(_grpHiddenLine);

            // -----------------------
            // Colors row
            // -----------------------
            var colorsRow = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2
            };
            colorsRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            colorsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            var lblColors = new Label
            {
                Text = "Colors:",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 6, 12, 0)
            };

            _cmbColors = new ComboBox
            {
                Width = 180,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbColors.Items.AddRange(new[] { "Color", "Grayscale", "Black & White" });
            _cmbColors.SelectedIndex = 0;

            colorsRow.Controls.Add(lblColors, 0, 0);
            colorsRow.Controls.Add(_cmbColors, 1, 0);

            AddRow(colorsRow);

            // -----------------------
            // PDF Options panel
            // -----------------------
            _pdfOptionsPanel = new WinForms.Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };

            var optLayout = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(10)
            };

            var chkViewLinks = new CheckBox { Text = "View links in blue (color prints only)", Checked = true, AutoSize = true, Tag = "ViewLinksInBlue" };
            var chkHideRef = new CheckBox { Text = "Hide ref/work planes", Checked = true, AutoSize = true, Tag = "HideRefWorkPlanes" };
            var chkHideTags = new CheckBox { Text = "Hide unreferenced view tags", Checked = true, AutoSize = true, Tag = "HideUnreferencedViewTags" };
            var chkHideScope = new CheckBox { Text = "Hide scope boxes", Checked = true, AutoSize = true, Tag = "HideScopeBoxes" };
            var chkHideCrop = new CheckBox { Text = "Hide crop boundaries", Checked = true, AutoSize = true, Tag = "HideCropBoundaries" };
            var chkReplaceHalftone = new CheckBox { Text = "Replace halftone with thin lines", Checked = false, AutoSize = true, Tag = "ReplaceHalftoneWithThinLines" };
            var chkMaskLines = new CheckBox { Text = "Region edges mask coincident lines", Checked = false, AutoSize = true, Tag = "RegionEdgesMaskCoincidentLines" };

            // FIX: Remove custom font/color - use consistent styling
            _chkPdfLayers = new CheckBox
            {
                Text = "Export with PDF layers (Revit categories)",
                Checked = false,
                AutoSize = true,
                Tag = "ExportWithLayers"
            };

            optLayout.Controls.AddRange(new Control[]
            {
                chkViewLinks, chkHideRef, chkHideTags, chkHideScope, chkHideCrop, chkReplaceHalftone, chkMaskLines, _chkPdfLayers
            });

            _pdfOptionsPanel.Controls.Add(optLayout);

            AddRow(_pdfOptionsPanel);

            // Assemble
            contentHost.Controls.Add(table);
            scroll.Controls.Add(contentHost);
            _tabPdf.Controls.Add(scroll);
        }

        private void BuildDwgSettings()
        {
            var layout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                Padding = new Padding(20)
            };

            // Version
            var verPanel = new FlowLayoutPanel { Width = 700, Height = 40 };
            var lblVer = new Label { Text = "DWG Version:", Width = 150, TextAlign = ContentAlignment.MiddleLeft };
            _cmbDwgVersion = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbDwgVersion.Items.AddRange(new[] { "2018", "2013", "2010", "2007", "2004", "2000" });
            _cmbDwgVersion.SelectedIndex = 0;
            verPanel.Controls.AddRange(new Control[] { lblVer, _cmbDwgVersion });

            // Scope - Fixed height, horizontal layout for radio buttons
            var grpScope = new GroupBox
            {
                Text = "Export Scope",
                Width = 700,
                Height = 55
            };
            var scopeLayout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(10, 8, 10, 8)
            };
            _rdDwgCurrentView = new RadioButton { Text = "Current view only", Checked = true, AutoSize = true, Margin = new Padding(0, 0, 30, 0) };
            _rdDwgAllViews = new RadioButton { Text = "All views", AutoSize = true };
            scopeLayout.Controls.AddRange(new Control[] { _rdDwgCurrentView, _rdDwgAllViews });
            grpScope.Controls.Add(scopeLayout);

            // Coordinate Base
            var coordPanel = new FlowLayoutPanel { Width = 700, Height = 40 };
            var lblCoord = new Label { Text = "Coordinate Base:", Width = 150, TextAlign = ContentAlignment.MiddleLeft };
            _cmbCoordinateBase = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbCoordinateBase.Items.AddRange(new[] { "Project", "Shared", "Internal" });
            _cmbCoordinateBase.SelectedIndex = 0;
            coordPanel.Controls.AddRange(new Control[] { lblCoord, _cmbCoordinateBase });

            // Units
            var unitsPanel = new FlowLayoutPanel { Width = 700, Height = 40 };
            var lblUnits = new Label { Text = "Units:", Width = 150, TextAlign = ContentAlignment.MiddleLeft };
            _cmbUnits = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbUnits.Items.AddRange(new[] { "Match Project", "Millimeters", "Centimeters", "Meters", "Inches", "Feet" });
            _cmbUnits.SelectedIndex = 0;
            unitsPanel.Controls.AddRange(new Control[] { lblUnits, _cmbUnits });

            // Options
            var optPanel = new WinForms.Panel { Width = 700, Height = 100 };
            var optLayout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(10) };
            _chkLineWeights = new CheckBox { Text = "Export line weights", Checked = true, AutoSize = true };
            _chkObjectData = new CheckBox { Text = "Export object data (properties)", Checked = false, AutoSize = true };
            optLayout.Controls.AddRange(new Control[] { _chkLineWeights, _chkObjectData });
            optPanel.Controls.Add(optLayout);

            layout.Controls.AddRange(new Control[] { verPanel, grpScope, coordPanel, unitsPanel, optPanel });
            _tabDwg.Controls.Add(layout);
        }

        private void LoadSettings()
        {
            // Load from config
            _chkExportPdf.Checked = _config.ExportPdf;
            _chkExportDwg.Checked = _config.ExportDwg;

            UpdateTabsVisibility();
        }

        private void OnFormatCheckChanged(object sender, EventArgs e)
        {
            _config.ExportPdf = _chkExportPdf.Checked;
            _config.ExportDwg = _chkExportDwg.Checked;

            UpdateTabsVisibility();
        }

        private void UpdateTabsVisibility()
        {
            _tabPdf.Enabled = _chkExportPdf.Checked;
            _tabDwg.Enabled = _chkExportDwg.Checked;
        }

        public void SaveSettings()
        {
            // PDF Settings
            _config.PdfSettings.Placement = _rdPdfCenter.Checked ? PaperPlacement.Center : PaperPlacement.Offset;
            _config.PdfSettings.OffsetX = (double)_numPdfOffsetX.Value;
            _config.PdfSettings.OffsetY = (double)_numPdfOffsetY.Value;
            _config.PdfSettings.Zoom = _rdZoomFit.Checked ? ZoomMode.FitToPage : ZoomMode.Custom;
            _config.PdfSettings.CustomZoomPercent = (double)_numZoomPercent.Value;
            _config.PdfSettings.HiddenLineMode = _rdVector.Checked ? HiddenLineProcessing.VectorProcessing : HiddenLineProcessing.RasterProcessing;
            _config.PdfSettings.Quality = (RasterQuality)_cmbRasterQuality.SelectedIndex;
            _config.PdfSettings.Colors = (ColorMode)_cmbColors.SelectedIndex;
            _config.PdfSettings.ExportWithLayers = _chkPdfLayers.Checked;

            // Find and save all PDF option checkboxes
            foreach (Control ctrl in _pdfOptionsPanel.Controls[0].Controls)
            {
                if (ctrl is CheckBox chk && chk.Tag != null)
                {
                    var prop = typeof(PdfSettings).GetProperty(chk.Tag.ToString());
                    prop?.SetValue(_config.PdfSettings, chk.Checked);
                }
            }

            // DWG Settings
            _config.DwgSettings.Version = (DwgVersion)_cmbDwgVersion.SelectedIndex;
            _config.DwgSettings.Scope = _rdDwgCurrentView.Checked ? DwgExportScope.CurrentView : DwgExportScope.AllViews;
            _config.DwgSettings.CoordinateBase = (DwgCoordinateBase)_cmbCoordinateBase.SelectedIndex;
            _config.DwgSettings.Units = (DwgUnits)_cmbUnits.SelectedIndex;
            _config.DwgSettings.ExportLineWeights = _chkLineWeights.Checked;
            _config.DwgSettings.ExportObjectData = _chkObjectData.Checked;
        }
    }
}