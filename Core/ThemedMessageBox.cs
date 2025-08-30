using System;
using System.Drawing;
using System.Windows.Forms;

namespace BWERevitPlugin.UI
{
    public static class ThemedMessageBox
    {
        // --- Simple wrappers ---------------------------------------------------
        public static void ShowInfo(string title, string message, IWin32Window owner = null)
            => Show(title, message, MessageType.Info, Buttons.Ok, owner);

        public static void ShowWarning(string title, string message, IWin32Window owner = null)
            => Show(title, message, MessageType.Warning, Buttons.Ok, owner);

        public static void ShowError(string title, string message, IWin32Window owner = null)
            => Show(title, message, MessageType.Error, Buttons.Ok, owner);

        public static bool Confirm(string title, string message, IWin32Window owner = null)
            => Show(title, message, MessageType.Question, Buttons.YesNo, owner) == DialogResult.Yes;

        /// <summary>Large, scrollable, read-only text window (great for previews or logs).</summary>
        public static void ShowLargeText(string title, string content, IWin32Window owner = null)
        {
            using (var f = new ThemedForm(title, MessageType.Info, Buttons.Ok, largeText: true))
            {
                f.SetContent(content);
                f.ShowDialog(owner);
            }
        }

        // --- Core --------------------------------------------------------------
        private static DialogResult Show(string title, string message, MessageType type, Buttons buttons, IWin32Window owner)
        {
            using (var f = new ThemedForm(title, type, buttons))
            {
                f.SetContent(message);
                return owner == null ? f.ShowDialog() : f.ShowDialog(owner);
            }
        }

        public enum MessageType { Info, Warning, Error, Question }
        public enum Buttons { Ok, OkCancel, YesNo }

        // --- Inner form --------------------------------------------------------
        private sealed class ThemedForm : Form
        {
            private readonly PictureBox _icon;
            private readonly Label _title;
            private readonly Control _body; // Label (small) or TextBox (largeText)
            private readonly FlowLayoutPanel _footer;
            private readonly Buttons _buttons;
            private readonly MessageType _type;

            public ThemedForm(string title, MessageType type, Buttons buttons, bool largeText = false)
            {
                _type = type;
                _buttons = buttons;

                Text = title;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                StartPosition = FormStartPosition.CenterParent;
                Size = largeText ? new Size(600, 680) : new Size(520, 280);
                KeyPreview = true;
                BackColor = UITheme.Colorx.Paper;

                // Icon
                _icon = new PictureBox
                {
                    Size = new Size(32, 32),
                    Location = new Point(20, 20),
                    SizeMode = PictureBoxSizeMode.StretchImage,
                    BackColor = Color.Transparent
                };
                _icon.Image = IconFor(type).ToBitmap();
                Controls.Add(_icon);

                // Title (BWE green section header)
                _title = new Label
                {
                    AutoSize = false,
                    Text = title,
                    Font = UITheme.Fonts.H2,
                    ForeColor = UITheme.Colorx.PrimaryLime,
                    Location = new Point(62, 22),
                    Size = new Size(ClientSize.Width - 82, 28),
                    BackColor = Color.Transparent
                };
                Controls.Add(_title);

                // Body
                if (largeText)
                {
                    var tb = new TextBox
                    {
                        Multiline = true,
                        ReadOnly = true,
                        ScrollBars = ScrollBars.Both,
                        WordWrap = false,
                        Location = new Point(20, 62),
                        Size = new Size(ClientSize.Width - 40, ClientSize.Height - 140),
                        BorderStyle = BorderStyle.FixedSingle,
                        Font = UITheme.Fonts.Small,
                        BackColor = UITheme.Colorx.Panel,
                        ForeColor = UITheme.Colorx.Text
                    };
                    _body = tb;
                }
                else
                {
                    var lbl = new Label
                    {
                        AutoSize = false,
                        Location = new Point(20, 62),
                        Size = new Size(ClientSize.Width - 40, 120),
                        Font = UITheme.Fonts.Body,
                        ForeColor = UITheme.Colorx.Text,
                        BackColor = Color.Transparent
                    };
                    _body = lbl;
                }
                Controls.Add(_body);

                // Footer buttons
                _footer = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.RightToLeft,
                    WrapContents = false,
                    Location = new Point(20, ClientSize.Height - UITheme.Metrics.OuterMargin - UITheme.Metrics.ButtonH),
                    Size = new Size(ClientSize.Width - 40, UITheme.Metrics.ButtonH),
                    Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                    BackColor = Color.Transparent
                };
                Controls.Add(_footer);

                BuildButtons();

                // Apply theme after all controls are created
                UITheme.ApplyTheme(this);

                // Ensure themed button colors are correct (apply after theme)
                foreach (Control c in _footer.Controls)
                {
                    if (c is Button b)
                    {
                        switch (b.DialogResult)
                        {
                            case DialogResult.OK:
                            case DialogResult.Yes:
                                UITheme.StyleButtonPrimary(b);
                                break;
                            case DialogResult.Cancel:
                            case DialogResult.No:
                                UITheme.StyleButtonDanger(b);
                                break;
                            default:
                                UITheme.StyleButtonNeutral(b);
                                break;
                        }
                    }
                }

                // Keyboard shortcuts
                KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Escape && CancelButton is Button cb)
                        cb.PerformClick();
                    if (e.KeyCode == Keys.Enter && AcceptButton is Button ab)
                        ab.PerformClick();
                };
            }

            private void BuildButtons()
            {
                Button btnPrimary, btnSecondary;

                switch (_buttons)
                {
                    case Buttons.Ok:
                        btnPrimary = NewButton("OK", DialogResult.OK);
                        AcceptButton = btnPrimary;
                        _footer.Controls.Add(btnPrimary);
                        break;

                    case Buttons.OkCancel:
                        btnPrimary = NewButton("OK", DialogResult.OK);
                        btnSecondary = NewButton("Cancel", DialogResult.Cancel);
                        AcceptButton = btnPrimary;
                        CancelButton = btnSecondary;
                        _footer.Controls.Add(btnSecondary);
                        _footer.Controls.Add(btnPrimary);
                        break;

                    case Buttons.YesNo:
                        btnPrimary = NewButton("Yes", DialogResult.Yes);
                        btnSecondary = NewButton("No", DialogResult.No);
                        AcceptButton = btnPrimary;
                        CancelButton = btnSecondary;
                        _footer.Controls.Add(btnSecondary);
                        _footer.Controls.Add(btnPrimary);
                        break;
                }
            }

            private Button NewButton(string text, DialogResult result)
            {
                return new Button
                {
                    Text = text.ToUpperInvariant(),
                    DialogResult = result,
                    Width = 120,
                    Height = UITheme.Metrics.ButtonH,
                    Margin = new Padding(8, 0, 0, 0),
                    Font = UITheme.Fonts.Button,
                    UseVisualStyleBackColor = false
                };
            }

            public void SetContent(string text)
            {
                if (_body is TextBox tb)
                    tb.Text = text ?? "";
                else if (_body is Label lbl)
                    lbl.Text = text ?? "";
            }

            private static Icon IconFor(MessageType type)
            {
                switch (type)
                {
                    case MessageType.Info: return SystemIcons.Information;
                    case MessageType.Warning: return SystemIcons.Warning;
                    case MessageType.Error: return SystemIcons.Error;
                    case MessageType.Question: return SystemIcons.Question;
                    default: return SystemIcons.Information;
                }
            }
        }
    }
}