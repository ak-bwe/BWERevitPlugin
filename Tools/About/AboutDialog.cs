using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using BWERevitPlugin.UI;

#if EXPIRATION_ENABLED
using BWERevitPlugin.Core.Security;
#endif

namespace BWERevitPlugin.Tools.About
{
    public sealed class AboutDialog : Form
    {
        private TableLayoutPanel _root;
        private Panel _header;
        private TableLayoutPanel _body;
        private Panel _footer;

        private Panel _aboutCard;
        private PictureBox _logo;
        private Label _version;
        private Label _build;
        private Label _aboutText;
        private TableLayoutPanel _licensePanel;

        private Panel _actionsCard;
        private Button _btnClose;

        public AboutDialog()
        {
            UITheme.SetupForm(this, "About BWE Automation Tools",
                new Size(900, 640));
            MinimizeBox = false;
            MaximizeBox = false;

            BuildUi();
            ApplyTheme();
            WireEvents();
        }

        private void BuildUi()
        {
            _root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                BackColor = UITheme.Colorx.Paper
            };
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
            _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            Controls.Add(_root);

            BuildHeader();
            BuildBody();
            BuildFooter();

            _root.Controls.Add(_header, 0, 0);
            _root.Controls.Add(_body, 0, 1);
            _root.Controls.Add(_footer, 0, 2);
        }

        private void BuildHeader()
        {
            _header = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.Colorx.PrimaryGrey,
                Padding = new Padding(UITheme.Metrics.OuterMargin, 14, UITheme.Metrics.OuterMargin, 8)
            };

            var title = new Label
            {
                Text = "BWE Revit Automation Tools",
                AutoSize = true,
                Font = UITheme.Fonts.H1,
                ForeColor = Color.White,
            };

            var tagline = new Label
            {
                Text = "Smart automation for Autodesk Revit workflows",
                AutoSize = true,
                Font = UITheme.Fonts.Label,
                ForeColor = Color.FromArgb(230, 230, 230),
                Location = new Point(0, 30)
            };

            _header.Controls.Add(title);
            _header.Controls.Add(tagline);
        }

        private void BuildBody()
        {
            _body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = UITheme.Colorx.Paper,
                Padding = new Padding(UITheme.Metrics.OuterMargin)
            };
            _body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
            _body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));

            _aboutCard = NewCard();
            BuildAboutCardContent(_aboutCard);

            _actionsCard = NewCard();
            BuildActionsCardContent(_actionsCard);

            _body.Controls.Add(_aboutCard, 0, 0);
            _body.Controls.Add(_actionsCard, 1, 0);
        }

        private void BuildFooter()
        {
            _footer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.Colorx.Panel,
                Padding = new Padding(UITheme.Metrics.OuterMargin, 12, UITheme.Metrics.OuterMargin, 12)
            };

            var copyright = new Label
            {
                Text = $"© {DateTime.Now:yyyy} Black and White Engineering · All rights reserved",
                AutoSize = true,
                ForeColor = UITheme.Colorx.TextSecondary,
                Dock = DockStyle.Left
            };

            _btnClose = new Button
            {
                Text = "CLOSE",
                Width = 120,
                Height = UITheme.Metrics.ButtonH,
                Anchor = AnchorStyles.Right | AnchorStyles.Bottom
            };
            UITheme.StyleButtonPrimary(_btnClose);

            var lay = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2
            };
            lay.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            lay.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            lay.Controls.Add(copyright, 0, 0);
            lay.Controls.Add(_btnClose, 1, 0);

            _footer.Controls.Add(lay);
        }

        private void BuildAboutCardContent(Panel parent)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                ColumnCount = 1,
                RowCount = 6,
                Padding = new Padding(18, 16, 18, 16)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // logo
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // title
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // version/build
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // about text
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // license
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _logo = new PictureBox
            {
                Size = new Size(96, 96),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Left
            };
            CreateBWELogo();

            var title = new Label
            {
                Text = "BWE Revit Automation Tools",
                AutoSize = true,
                Font = UITheme.Fonts.H1,
                ForeColor = UITheme.Colorx.PrimaryLime,
                Margin = new Padding(0, 8, 0, 0)
            };

            _version = new Label
            {
                Text = $"Version {GetVersionString()}",
                AutoSize = true,
                Font = UITheme.Fonts.Label,
                ForeColor = UITheme.Colorx.TextSecondary,
                Margin = new Padding(0, 6, 0, 0)
            };

            _build = new Label
            {
                Text = GetBuildInfo(),
                AutoSize = true,
                Font = UITheme.Fonts.Caption,
                ForeColor = UITheme.Colorx.TextSecondary,
                Margin = new Padding(0, 0, 0, 6)
            };

            _aboutText = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Top,
                Height = 72,
                Text = "A comprehensive suite of automation tools designed to enhance productivity " +
                       "and streamline workflows in Autodesk Revit. Built for architects, engineers, " +
                       "and BIM professionals who demand efficiency and precision.",
                Font = UITheme.Fonts.Body,
                ForeColor = UITheme.Colorx.Text
            };

            _licensePanel = BuildLicensePanel();

            layout.Controls.Add(_logo, 0, 0);
            layout.Controls.Add(title, 0, 1);
            layout.Controls.Add(_version, 0, 2);
            layout.Controls.Add(_build, 0, 3);
            layout.Controls.Add(_aboutText, 0, 4);
            layout.Controls.Add(_licensePanel, 0, 5);

            parent.Controls.Add(layout);
        }

        private void BuildActionsCardContent(Panel parent)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                ColumnCount = 1,
                RowCount = 6,
                Padding = new Padding(18, 16, 18, 16)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var actionsTitle = new Label
            {
                Text = "Quick Actions",
                AutoSize = true,
                Font = UITheme.Fonts.H2,
                ForeColor = UITheme.Colorx.LogoBlack,
                Margin = new Padding(0, 0, 0, 8)
            };

            var btnCheckUpdates = NewActionButton("CHECK FOR UPDATES", () =>
                OpenUrl("https://github.com/atul-arch/BWERevitPlugin/releases"));

            var btnChangelog = NewActionButton("VIEW RELEASE NOTES", () =>
                OpenUrl("https://github.com/atul-arch/BWERevitPlugin/releases"));

            var btnDocs = NewActionButton("DOCUMENTATION", () =>
                OpenUrl("https://bw-engineering.com"));

            var btnSupport = NewActionButton("SUPPORT", () =>
                OpenUrl("mailto:support@bw-engineering.com"));

            layout.Controls.Add(actionsTitle, 0, 0);
            layout.Controls.Add(btnCheckUpdates, 0, 1);
            layout.Controls.Add(btnChangelog, 0, 2);
            layout.Controls.Add(btnDocs, 0, 3);
            layout.Controls.Add(btnSupport, 0, 4);

            parent.Controls.Add(layout);
        }

        private Panel NewCard() => new Panel
        {
            BackColor = UITheme.Colorx.Panel,
            Dock = DockStyle.Fill,
            Padding = new Padding(0),
            Margin = new Padding(0, 0, UITheme.Metrics.Gutters, 0),
            BorderStyle = BorderStyle.FixedSingle
        };

        private Button NewActionButton(string text, Action onClick)
        {
            var b = new Button
            {
                Text = text,
                Height = UITheme.Metrics.ButtonH,
                Dock = DockStyle.Top,
                Margin = new Padding(0, 6, 0, 0)
            };
            UITheme.StyleButtonNeutral(b);
            b.Click += (_, __) => onClick?.Invoke();
            return b;
        }

        private void CreateBWELogo()
        {
            var s = 96;
            var bmp = new Bitmap(s, s);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var b = new SolidBrush(UITheme.Colorx.LogoBlack))
                    g.FillEllipse(b, 0, 0, s, s);

                using (var f = new Font("Segoe UI", s * 0.44f, FontStyle.Bold))
                {
                    var text = "&";
                    var size = g.MeasureString(text, f);
                    var x = (s - size.Width) / 2;
                    var y = (s - size.Height) / 2;
                    g.DrawString(text, f, Brushes.White, x, y);
                }
            }
            _logo.Image = bmp;
        }

        private string GetVersionString()
        {
            try
            {
                var v = Assembly.GetExecutingAssembly().GetName().Version;
                return $"{v.Major}.{v.Minor}.{v.Build}";
            }
            catch { return "1.0.0"; }
        }

        private string GetBuildInfo()
        {
            try
            {
                var build = File.GetLastWriteTime(Assembly.GetExecutingAssembly().Location);
                return $"Build {build:yyyy-MM-dd} · Revit 2024";
            }
            catch { return "Build unknown · Revit 2024"; }
        }

        private TableLayoutPanel BuildLicensePanel()
        {
            var panel = new TableLayoutPanel
            {
                ColumnCount = 2,
                RowCount = 2,
                Dock = DockStyle.Top,
                BackColor = Color.White,
                Padding = new Padding(12),
                Margin = new Padding(0, 14, 0, 0),
                AutoSize = true,
                BorderStyle = BorderStyle.FixedSingle
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70f));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));

            var title = new Label
            {
                Text = "LICENSE",
                AutoSize = true,
                Font = UITheme.Fonts.Small,
                ForeColor = UITheme.Colorx.PrimaryGrey
            };

            var status = new Label
            {
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill,
                Font = UITheme.Fonts.Small,
                ForeColor = Color.White,
                BackColor = UITheme.Colorx.Success,
                Height = UITheme.Metrics.ButtonH - 6,
                Margin = new Padding(0)
            };

            var expires = new Label
            {
                Text = "Expires: —",
                AutoSize = true,
                Font = UITheme.Fonts.Small,
                ForeColor = UITheme.Colorx.Text
            };

            var daysLeft = new Label
            {
                TextAlign = ContentAlignment.MiddleRight,
                Dock = DockStyle.Fill,
                Font = UITheme.Fonts.Small,
                ForeColor = UITheme.Colorx.TextSecondary
            };

#if EXPIRATION_ENABLED
            try
            {
                var info = ExpirationManager.GetExpirationInfo();
                var isExpired = info.IsExpired;
                var critical = info.IsInCriticalPeriod;

                status.Text = isExpired ? "EXPIRED" : critical ? "EXPIRING" : "ACTIVE";
                status.BackColor = isExpired ? UITheme.Colorx.Error
                    : critical ? UITheme.Colorx.Warning
                    : UITheme.Colorx.Success;

                expires.Text = $"Expires: {info.ExpirationDate:MMM dd, yyyy}";
                daysLeft.Text = isExpired ? "Expired" : $"{info.DaysRemaining} days left";
            }
            catch
            {
                status.Text = "ACTIVE";
                status.BackColor = UITheme.Colorx.Success;
                expires.Text = "Expires: Nov";
                daysLeft.Text = "—";
            }
#else
            status.Text = "ACTIVE";
            status.BackColor = UITheme.Colorx.Success;
            expires.Text = "Expires: Nov";
            daysLeft.Text = "—";
#endif

            panel.Controls.Add(title, 0, 0);
            panel.Controls.Add(status, 1, 0);
            panel.Controls.Add(expires, 0, 1);
            panel.Controls.Add(daysLeft, 1, 1);

            return panel;
        }

        private void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to open link:\n{ex.Message}", "BWE", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ApplyTheme()
        {
            UITheme.Apply(this);
            UITheme.ApplyTheme(_aboutCard);
            UITheme.ApplyTheme(_actionsCard);
        }

        private void WireEvents()
        {
            _btnClose.Click += (_, __) => DialogResult = DialogResult.OK;

            // Use Load/Shown/Resize instead of BeginInvoke in constructor
            this.Load += (_, __) => UpdateResponsiveLayout();
            this.Shown += (_, __) => UpdateResponsiveLayout();
            this.Resize += (_, __) => UpdateResponsiveLayout();
        }

        private void UpdateResponsiveLayout()
        {
            if (Disposing || IsDisposed) return;
            if (_body == null || _body.IsDisposed) return;
            if (!IsHandleCreated || !_body.IsHandleCreated) return;

            var twoCols = Width >= 900;

            _body.SuspendLayout();
            _body.ColumnStyles.Clear();
            _body.RowStyles.Clear();

            if (twoCols)
            {
                _body.ColumnCount = 2;
                _body.RowCount = 1;
                _body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
                _body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));

                _body.SetCellPosition(_aboutCard, new TableLayoutPanelCellPosition(0, 0));
                _body.SetCellPosition(_actionsCard, new TableLayoutPanelCellPosition(1, 0));
            }
            else
            {
                _body.ColumnCount = 1;
                _body.RowCount = 2;
                _body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
                _body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                _body.RowStyles.Add(new RowStyle(SizeType.AutoSize));

                _body.SetCellPosition(_aboutCard, new TableLayoutPanelCellPosition(0, 0));
                _body.SetCellPosition(_actionsCard, new TableLayoutPanelCellPosition(0, 1));
            }

            _body.ResumeLayout();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _logo?.Image?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
