using System;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;

namespace BWERevitPlugin.UI
{
    /// <summary>Centralized palette + metrics + style helpers for WinForms dialogs.</summary>
    public static class UITheme
    {
        // ---- BWE Brand Colors ----
        public static class Colorx
        {
            // Primary Brand Colors
            public static readonly Color LogoBlack = Color.FromArgb(35, 31, 32);      // #231f20
            public static readonly Color PrimaryGrey = Color.FromArgb(109, 110, 113); // #6d6e71  
            public static readonly Color PrimaryLime = Color.FromArgb(141, 198, 63);  // #8dc63f
            public static readonly Color LogoWhite = Color.White;                     // #ffffff

            // Supplementary Colors
            public static readonly Color BWEOrange = Color.FromArgb(230, 139, 69);    // #e68b45
            public static readonly Color BWEDarkMagenta = Color.FromArgb(181, 57, 153); // #b53999
            public static readonly Color BWESkyBlue = Color.FromArgb(64, 171, 199);   // #40abc7
            public static readonly Color BWECobaltBlue = Color.FromArgb(52, 80, 160); // #3450a0

            // UI Neutrals (Updated for softer look)
            public static readonly Color Paper = Color.White;
            public static readonly Color Panel = Color.FromArgb(248, 249, 250);       // #f8f9fa
            public static readonly Color BorderGrey = Color.FromArgb(222, 226, 230);  // #dee2e6
            public static readonly Color TextSecondary = Color.FromArgb(108, 117, 125); // #6c757d

            // Grid Colors (NEW - Softer/Modern)
            public static readonly Color GridHeader = Color.FromArgb(233, 236, 239);  // #e9ecef - Light grey
            public static readonly Color GridHeaderText = Color.FromArgb(73, 80, 87); // #495057 - Dark grey text
            public static readonly Color GridSelection = Color.FromArgb(232, 245, 233); // #e8f5e9 - Soft lime tint
            public static readonly Color GridSelectionText = Color.FromArgb(33, 37, 41); // #212529 - Near black

            // Semantic colors for different button types
            public static readonly Color Text = LogoBlack;                 // Main text
            public static readonly Color ButtonNeutral = PrimaryGrey;      // Default buttons
            public static readonly Color ButtonPrimary = PrimaryLime;      // Primary actions
            public static readonly Color ButtonDanger = BWEOrange;         // Cancel/Delete
            public static readonly Color ButtonAccent = BWESkyBlue;        // Special actions

            // Status colors
            public static readonly Color Success = PrimaryLime;
            public static readonly Color Warning = BWEOrange;
            public static readonly Color Error = Color.FromArgb(220, 53, 69);         // #dc3545 - Bootstrap red
            public static readonly Color Info = BWESkyBlue;
        }

        // ---- Layout Metrics ----
        public static class Metrics
        {
            public const int OuterMargin = 24;
            public const int Gutters = 12;
            public const int RowGap = 12;
            public const int ButtonH = 40;
            public const int ButtonW = 120;
            public const int Corner = 8;

            // Form sizing helpers
            public const int SmallFormWidth = 480;
            public const int MediumFormWidth = 680;
            public const int LargeFormWidth = 900;
            public const int SmallFormHeight = 400;
            public const int MediumFormHeight = 600;
            public const int LargeFormHeight = 800;
        }

        // ---- Typography (Updated - Consistent sizing) ----
        public static class Fonts
        {
            // All UI text uses consistent 9-10pt sizing
            public static readonly Font Title = new Font("Segoe UI Semibold", 11f, FontStyle.Regular);
            public static readonly Font H1 = new Font("Segoe UI Semibold", 10f, FontStyle.Regular);
            public static readonly Font H2 = new Font("Segoe UI", 10f, FontStyle.Regular);

            // Body text
            public static readonly Font Label = new Font("Segoe UI", 9f, FontStyle.Regular);
            public static readonly Font Body = new Font("Segoe UI", 9f, FontStyle.Regular);
            public static readonly Font Small = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            public static readonly Font Caption = new Font("Segoe UI", 8f, FontStyle.Regular);

            // UI Elements
            public static readonly Font Button = new Font("Segoe UI Semibold", 9f, FontStyle.Regular);
            public static readonly Font GridHeader = new Font("Segoe UI Semibold", 9f, FontStyle.Regular);
        }

        // ---- Entry Points ----
        public static void ApplyTheme(Form f) => Apply(f);
        public static void Apply(Form f)
        {
            if (f == null) return;
            f.BackColor = Colorx.Paper;
            f.Font = Fonts.Body;
            f.AutoScaleMode = AutoScaleMode.Dpi;

            // Set reasonable defaults if not specified
            if (f.StartPosition == FormStartPosition.WindowsDefaultLocation)
                f.StartPosition = FormStartPosition.CenterParent;

            foreach (Control c in f.Controls)
                ApplyToControl(c);
        }

        public static void ApplyTheme(Control c) => ApplyToControl(c);

        // ---- Control-Level Styling ----
        public static void ApplyToControl(Control c)
        {
            switch (c)
            {
                case Label lab:
                    {
                        var tag = lab.Tag as string;
                        bool isTitle = (tag == "Title") || lab.Font.Size >= 16f;
                        bool isH1 = (tag == "H1") || (!isTitle && lab.Font.Size >= 14f);
                        bool isH2 = (tag == "H2") || (!isTitle && !isH1 && lab.Font.Size >= 11f && lab.Font.Size < 14f);

                        if (isTitle)
                        {
                            lab.Font = Fonts.Title;
                            lab.ForeColor = Colorx.PrimaryLime;
                        }
                        else if (isH1)
                        {
                            lab.Font = Fonts.H1;
                            lab.ForeColor = Colorx.LogoBlack;
                        }
                        else if (isH2)
                        {
                            lab.Font = Fonts.H2;
                            lab.ForeColor = Colorx.PrimaryGrey;
                        }
                        else
                        {
                            lab.Font = Fonts.Label;
                            lab.ForeColor = Colorx.Text;
                        }
                        break;
                    }

                case TextBox tb:
                    tb.BorderStyle = BorderStyle.FixedSingle;
                    tb.BackColor = Colorx.Paper;
                    tb.ForeColor = Colorx.Text;
                    break;

                case ComboBox cb:
                    cb.BackColor = Colorx.Paper;
                    cb.ForeColor = Colorx.Text;
                    break;

                case NumericUpDown nud:
                    nud.BackColor = Colorx.Paper;
                    nud.ForeColor = Colorx.Text;
                    break;

                case CheckBox chk:
                    chk.ForeColor = Colorx.Text;
                    chk.BackColor = Color.Transparent;
                    break;

                case RadioButton rb:
                    rb.ForeColor = Colorx.Text;
                    rb.BackColor = Color.Transparent;
                    break;

                case GroupBox gb:
                    gb.ForeColor = Colorx.PrimaryGrey;
                    gb.BackColor = Color.Transparent;
                    gb.Padding = new Padding(10, 18, 10, 10);
                    break;

                case Panel p:
                    if (p.BackColor == SystemColors.Control) // Only change if default
                        p.BackColor = Colorx.Panel;
                    break;

                case DataGridView dgv:
                    ApplyGridTheme(dgv);
                    break;

                case Button b:
                    // Default any un-styled button to "neutral" unless already styled
                    if (b.FlatStyle != FlatStyle.Flat) // Only apply if not already themed
                        StyleButtonNeutral(b);
                    break;

                case ListView lv:
                    ApplyListViewTheme(lv);
                    break;

                case TreeView tv:
                    ApplyTreeViewTheme(tv);
                    break;
            }

            // Recursively apply to child controls
            foreach (Control child in c.Controls)
                ApplyToControl(child);
        }

        // ---- Specialized Control Themes ----

        public static void ApplyGridTheme(DataGridView dgv)
        {
            dgv.BackgroundColor = Colorx.Paper;
            dgv.BorderStyle = BorderStyle.FixedSingle;
            dgv.GridColor = Colorx.BorderGrey;

            // Cell styling
            dgv.DefaultCellStyle.BackColor = Colorx.Paper;
            dgv.DefaultCellStyle.ForeColor = Colorx.Text;
            dgv.DefaultCellStyle.Font = Fonts.Body;

            // Selection - Soft lime tint (NEW)
            dgv.DefaultCellStyle.SelectionBackColor = Colorx.GridSelection;
            dgv.DefaultCellStyle.SelectionForeColor = Colorx.GridSelectionText;

            // Header styling - Light grey with dark text (NEW)
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Colorx.GridHeader;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Colorx.GridHeaderText;
            dgv.ColumnHeadersDefaultCellStyle.Font = Fonts.GridHeader;
            dgv.EnableHeadersVisualStyles = false;
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;

            dgv.RowHeadersDefaultCellStyle.BackColor = Colorx.Panel;
            dgv.RowHeadersDefaultCellStyle.ForeColor = Colorx.Text;

            // Alternating rows for better readability (optional)
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(252, 252, 252); // Very subtle
        }

        public static void ApplyListViewTheme(ListView lv)
        {
            lv.BackColor = Colorx.Paper;
            lv.ForeColor = Colorx.Text;
            lv.BorderStyle = BorderStyle.FixedSingle;
        }

        public static void ApplyTreeViewTheme(TreeView tv)
        {
            tv.BackColor = Colorx.Paper;
            tv.ForeColor = Colorx.Text;
            tv.BorderStyle = BorderStyle.FixedSingle;
            tv.LineColor = Colorx.BorderGrey;
        }

        // ---- Button Styles ----

        public static void StyleButtonPrimary(Button b) => BaseButton(b, Colorx.ButtonPrimary);
        public static void StyleButtonAccent(Button b) => BaseButton(b, Colorx.ButtonAccent);
        public static void StyleButtonDanger(Button b) => BaseButton(b, Colorx.ButtonDanger);
        public static void StyleButtonNeutral(Button b) => BaseButton(b, Colorx.ButtonNeutral);

        private static void BaseButton(Button b, Color backColor)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = backColor;
            b.ForeColor = Color.White;

            b.AutoSize = false;
            if (b.Height < Metrics.ButtonH) // Only set if not already sized
                b.Height = Metrics.ButtonH;
            b.Font = Fonts.Button;

            // Use default WinForms renderer for crisp text
            b.UseCompatibleTextRendering = false;
            b.TextAlign = ContentAlignment.MiddleCenter;
            b.Cursor = Cursors.Hand;

            // Remove existing hover handlers to avoid duplicates
            b.MouseEnter -= OnHover;
            b.MouseLeave -= OnLeave;

            // Add hover effects
            b.MouseEnter += OnHover;
            b.MouseLeave += OnLeave;
        }

        private static void OnHover(object s, EventArgs e)
        {
            if (s is Button b)
                b.BackColor = ControlPaint.Light(b.BackColor, 0.15f);
        }

        private static void OnLeave(object s, EventArgs e)
        {
            if (s is Button b)
                b.BackColor = ControlPaint.Dark(b.BackColor, -0.15f);
        }

        // ---- Layout Helpers ----

        /// <summary>Left margin with optional offset</summary>
        public static int L(int offset = 0) => Metrics.OuterMargin + offset;

        /// <summary>Top position for row-based layout</summary>
        public static int T(int row) => Metrics.OuterMargin + (row * (Metrics.RowGap + 25));

        /// <summary>Standard form padding</summary>
        public static Padding FormPadding => new Padding(Metrics.OuterMargin);

        /// <summary>Standard control margin</summary>
        public static Padding ControlMargin => new Padding(3);

        // ---- Form Helpers ----

        /// <summary>Apply consistent form styling</summary>
        public static void SetupForm(Form form, string title, Size? size = null)
        {
            form.Text = title;
            form.StartPosition = FormStartPosition.CenterParent;
            form.FormBorderStyle = FormBorderStyle.Sizable;
            form.MinimizeBox = false;
            form.MaximizeBox = true;
            form.ShowInTaskbar = false;
            form.BackColor = Colorx.Paper;
            form.Font = Fonts.Body;

            if (size.HasValue)
            {
                form.Size = size.Value;
                form.MinimumSize = new Size(
                    Math.Min(size.Value.Width, Metrics.SmallFormWidth),
                    Math.Min(size.Value.Height, Metrics.SmallFormHeight)
                );
            }
        }
    }
}