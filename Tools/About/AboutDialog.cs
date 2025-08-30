using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

using BWERevitPlugin.UI;

namespace BWERevitPlugin.Tools.About
{
    /// <summary>
    /// Professional About dialog for BWE Revit Plugin
    /// </summary>
    public sealed class AboutDialog : Form
    {
        private TableLayoutPanel _mainLayout;
        private Panel _headerPanel;
        private Panel _contentPanel;
        private Panel _footerPanel;

        private Label _titleLabel;
        private Label _taglineLabel;
        private PictureBox _logoBox;
        private Label _versionLabel;
        private Label _descriptionLabel;
        private FlowLayoutPanel _linksPanel;
        private FlowLayoutPanel _buttonsPanel;

        // ✅ FIX: declare the missing field so later references compile.
        private TableLayoutPanel _licensePanel;

        public AboutDialog()
        {
            InitializeDialog();
            CreateControls();
            ApplyTheme();
            SetupEventHandlers();
        }

        private void InitializeDialog()
        {
            Text = "About BWE Automation Tools";
            Size = new Size(600, 500);
            MinimumSize = new Size(500, 400);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = UITheme.Colorx.Paper;
            Font = UITheme.Fonts.Body;
        }

        private void CreateControls()
        {
            // Main layout
            _mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };
            _mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80f));  // Header
            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));  // Content
            _mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60f));  // Footer

            // Header panel
            CreateHeaderPanel();
            _mainLayout.Controls.Add(_headerPanel, 0, 0);

            // Content panel
            CreateContentPanel();
            _mainLayout.Controls.Add(_contentPanel, 0, 1);

            // Footer panel
            CreateFooterPanel();
            _mainLayout.Controls.Add(_footerPanel, 0, 2);

            Controls.Add(_mainLayout);
        }

        private void CreateHeaderPanel()
        {
            _headerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.Colorx.PrimaryGrey,
                Padding = new Padding(20, 12, 20, 12)
            };

            _titleLabel = new Label
            {
                Text = "BWE Revit Automation Tools",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(20, 12)
            };

            _taglineLabel = new Label
            {
                Text = "Smart automation for Autodesk Revit workflows",
                Font = UITheme.Fonts.Body,
                ForeColor = Color.FromArgb(220, 220, 220),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(20, 38)
            };

            _headerPanel.Controls.Add(_titleLabel);
            _headerPanel.Controls.Add(_taglineLabel);
        }

        private void CreateContentPanel()
        {
            _contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.Colorx.Paper,
                Padding = new Padding(30, 20, 30, 20),
                AutoScroll = true
            };

            int yPos = 10;

            // Logo
            CreateLogo(yPos);
            yPos += 120;

            // Version info
            CreateVersionInfo(yPos);
            yPos += 60;

            // Description
            CreateDescription(yPos);
            yPos += 80;

            // License info (if expiration enabled)
            CreateLicenseInfo(yPos);
            yPos += 100;

            // Links
            CreateLinks(yPos);
        }

        private void CreateLogo(int yPos)
        {
            _logoBox = new PictureBox
            {
                Size = new Size(80, 80),
                Location = new Point((_contentPanel.Width - 80) / 2, yPos),
                SizeMode = PictureBoxSizeMode.Zoom,
                Anchor = AnchorStyles.Top,
                BackColor = Color.Transparent
            };

            // Create a simple BWE logo
            CreateBWELogo();
            _contentPanel.Controls.Add(_logoBox);
        }

        private void CreateBWELogo()
        {
            var logoSize = 80;
            var bitmap = new Bitmap(logoSize, logoSize);

            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // Draw BWE circle logo
                using (var brush = new SolidBrush(UITheme.Colorx.LogoBlack))
                {
                    g.FillEllipse(brush, 0, 0, logoSize, logoSize);
                }

                // Draw "&" symbol
                using (var font = new Font("Segoe UI", logoSize * 0.4f, FontStyle.Bold))
                {
                    var text = "&";
                    var textSize = g.MeasureString(text, font);
                    var x = (logoSize - textSize.Width) / 2;
                    var y = (logoSize - textSize.Height) / 2;

                    g.DrawString(text, font, Brushes.White, x, y);
                }
            }

            _logoBox.Image = bitmap;
        }

        private void CreateVersionInfo(int yPos)
        {
            _versionLabel = new Label
            {
                Text = GetVersionString(),
                Font = UITheme.Fonts.H2,
                ForeColor = UITheme.Colorx.PrimaryLime,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(20, yPos),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            _contentPanel.Controls.Add(_versionLabel);

            var buildInfoLabel = new Label
            {
                Text = GetBuildInfo(),
                Font = UITheme.Fonts.Small,
                ForeColor = UITheme.Colorx.TextSecondary,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(20, yPos + 25),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            _contentPanel.Controls.Add(buildInfoLabel);
        }

        private void CreateDescription(int yPos)
        {
            _descriptionLabel = new Label
            {
                Text = "A comprehensive suite of automation tools designed to enhance productivity " +
                       "and streamline workflows in Autodesk Revit. Built for architects, engineers, " +
                       "and BIM professionals who demand efficiency and precision.",
                Font = UITheme.Fonts.Body,
                ForeColor = UITheme.Colorx.Text,
                BackColor = Color.Transparent,
                Location = new Point(20, yPos),
                Size = new Size(_contentPanel.Width - 70, 60),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            _contentPanel.Controls.Add(_descriptionLabel);
        }

        private void CreateLicenseInfo(int yPos)
        {
#if EXPIRATION_ENABLED
            try
            {
                var expirationInfo = BWERevitPlugin.Core.Security.ExpirationManager.GetExpirationInfo();

                _licensePanel = new TableLayoutPanel
                {
                    Location = new Point(20, yPos),
                    Size = new Size(_contentPanel.Width - 70, 60),
                    ColumnCount = 2,
                    RowCount = 2,
                    BackColor = UITheme.Colorx.Panel,
                    BorderStyle = BorderStyle.FixedSingle,
                    Padding = new Padding(12),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };

                _licensePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70f));
                _licensePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));

                var statusColor = expirationInfo.IsExpired ? UITheme.Colorx.Error :
                                  expirationInfo.IsInCriticalPeriod ? UITheme.Colorx.Warning :
                                  UITheme.Colorx.Success;

                var licenseTitle = new Label
                {
                    Text = "LICENSE STATUS",
                    Font = new Font(UITheme.Fonts.Small.FontFamily, UITheme.Fonts.Small.Size, FontStyle.Bold),
                    ForeColor = UITheme.Colorx.PrimaryGrey
                };

                var statusChip = new Label
                {
                    Text = expirationInfo.IsExpired ? "EXPIRED" :
                           expirationInfo.IsInCriticalPeriod ? "EXPIRING" : "ACTIVE",
                    Font = UITheme.Fonts.Small,
                    ForeColor = Color.White,
                    BackColor = statusColor,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Fill
                };

                var expiryLabel = new Label
                {
                    Text = $"Expires: {expirationInfo.ExpirationDate:MMM dd, yyyy}",
                    Font = UITheme.Fonts.Small,
                    ForeColor = UITheme.Colorx.Text
                };

                var daysLabel = new Label
                {
                    Text = expirationInfo.IsExpired ? "Expired" : $"{expirationInfo.DaysRemaining} days left",
                    Font = UITheme.Fonts.Small,
                    ForeColor = UITheme.Colorx.TextSecondary,
                    TextAlign = ContentAlignment.MiddleRight,
                    Dock = DockStyle.Fill
                };

                _licensePanel.Controls.Add(licenseTitle, 0, 0);
                _licensePanel.Controls.Add(statusChip, 1, 0);
                _licensePanel.Controls.Add(expiryLabel, 0, 1);
                _licensePanel.Controls.Add(daysLabel, 1, 1);

                _contentPanel.Controls.Add(_licensePanel);
            }
            catch
            {
                // Fallback if expiration info fails
                CreateSimpleLicenseInfo(yPos);
            }
#else
            CreateSimpleLicenseInfo(yPos);
#endif
        }

        private void CreateSimpleLicenseInfo(int yPos)
        {
            var licenseLabel = new Label
            {
                Text = "© 2025 Black and White Engineering. All rights reserved.",
                Font = UITheme.Fonts.Small,
                ForeColor = UITheme.Colorx.TextSecondary,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(20, yPos),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            _contentPanel.Controls.Add(licenseLabel);
        }

        private void CreateLinks(int yPos)
        {
            _linksPanel = new FlowLayoutPanel
            {
                Location = new Point(20, yPos),
                Size = new Size(_contentPanel.Width - 70, 30),
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            AddLink("Documentation", "https://docs.bwe-example.com");
            AddSeparator();
            AddLink("Support", "mailto:support@bw-engineering.com");
            AddSeparator();
            AddLink("Website", "https://bw-engineering.com");

            _contentPanel.Controls.Add(_linksPanel);
        }

        private void AddLink(string text, string url)
        {
            var link = new LinkLabel
            {
                Text = text,
                Font = UITheme.Fonts.Small,
                LinkColor = UITheme.Colorx.BWESkyBlue,
                VisitedLinkColor = UITheme.Colorx.BWESkyBlue,
                ActiveLinkColor = UITheme.Colorx.PrimaryLime,
                AutoSize = true,
                BackColor = Color.Transparent
            };

            link.LinkClicked += (s, e) => OpenUrl(url);
            _linksPanel.Controls.Add(link);
        }

        private void AddSeparator()
        {
            var separator = new Label
            {
                Text = "•",
                Font = UITheme.Fonts.Small,
                ForeColor = UITheme.Colorx.TextSecondary,
                AutoSize = true,
                BackColor = Color.Transparent,
                Margin = new Padding(8, 0, 8, 0)
            };
            _linksPanel.Controls.Add(separator);
        }

        private void CreateFooterPanel()
        {
            _footerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.Colorx.Panel,
                Padding = new Padding(20, 15, 20, 15)
            };

            _buttonsPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };

            var closeButton = new Button
            {
                Text = "CLOSE",
                DialogResult = DialogResult.OK,
                AutoSize = false,
                Size = new Size(100, UITheme.Metrics.ButtonH)
            };

            UITheme.StyleButtonPrimary(closeButton);
            _buttonsPanel.Controls.Add(closeButton);
            _footerPanel.Controls.Add(_buttonsPanel);
        }

        private void ApplyTheme()
        {
            UITheme.ApplyTheme(this);
        }

        private void SetupEventHandlers()
        {
            Resize += (s, e) =>
            {
                if (_logoBox != null)
                    _logoBox.Location = new Point(((_contentPanel?.Width ?? ClientSize.Width) - 80) / 2, _logoBox.Location.Y);
            };
        }

        private string GetVersionString()
        {
            try
            {
                var version = Assembly.GetExecutingAssembly().GetName().Version;
                return $"Version {version.Major}.{version.Minor}.{version.Build}";
            }
            catch
            {
                return "Version 1.0.0";
            }
        }

        private string GetBuildInfo()
        {
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                var buildDate = File.GetLastWriteTime(assembly.Location);
                return $"Build {buildDate:yyyy-MM-dd} • Revit 2024";
            }
            catch
            {
                return "Build 2025-01-01 • Revit 2024";
            }
        }

        private void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to open link: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _logoBox?.Image?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
