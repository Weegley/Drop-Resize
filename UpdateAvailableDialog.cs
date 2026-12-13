using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace DropResize
{
    internal static class UpdateLinks
    {
        internal const string Repository = "https://github.com/Weegley/Drop-Resize";

        internal static LinkLabel Create(string text, string url)
        {
            var link = new LinkLabel { AutoSize = true, Text = text, UseMnemonic = false };
            link.Links.Clear();
            link.Links.Add(0, text.Length, url);
            link.LinkClicked += Open;
            return link;
        }

        private static void Open(object sender, LinkLabelLinkClickedEventArgs e)
        {
            var url = e.Link.LinkData as string;
            if (string.IsNullOrWhiteSpace(url)) return;
            try
            {
                using (Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })) { }
            }
            catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
            {
                MessageBox.Show((Control)sender, UiText.LinkError + Environment.NewLine + ex.Message,
                    "Drop&Resize", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    public class UpdateAvailableDialog : Form
    {
        public UpdateAvailableDialog(UpdateInfo update, string checkError = null)
        {
            Text = update == null ? UiText.Changelog : UiText.UpdateTitle;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = SystemFonts.MessageBoxFont;
            ClientSize = new Size(610, update == null ? 210 : 484);
            MinimumSize = new Size(490, update == null ? 240 : 360);
            Padding = new Padding(18);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int row = 0; row < 5; row++)
                layout.RowStyles.Add(row == 2 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
            Controls.Add(layout);

            layout.Controls.Add(new Label
            {
                AutoSize = true,
                Font = new Font(Font.FontFamily, 12, FontStyle.Bold),
                Text = update == null ? UiText.Changelog : string.Format(UiText.NewVersion, update.VersionText),
                Margin = new Padding(0, 0, 0, 8)
            }, 0, 0);
            layout.Controls.Add(new Label
            {
                AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 12),
                Text = update == null ? checkError ?? UiText.NoUpdate :
                    update.UseInstaller ? UiText.SetupPrompt : UiText.ZipPrompt
            }, 0, 1);

            // Render GitHub Markdown as selectable plain text. Never load remote markup or images.
            if (update != null)
            {
                layout.Controls.Add(new TextBox
                {
                    Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                    BackColor = SystemColors.Window, Margin = Padding.Empty, Text = FormatNotes(update.ReleaseNotes), TabIndex = 1
                }, 0, 2);
            }

            var links = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 10, 0, 10) };
            links.Controls.Add(UpdateLinks.Create(UiText.Repository, UpdateLinks.Repository));
            if (update != null)
            {
                var package = update.UseInstaller ? Installation.SetupName : Installation.PortableName;
                links.Controls.Add(UpdateLinks.Create(UiText.Download + package, update.DownloadUrl));
            }
            layout.Controls.Add(links, 0, 3);

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Margin = Padding.Empty
            };
            var close = new Button
            {
                Text = update == null ? UiText.Close : UiText.Later,
                DialogResult = DialogResult.Cancel, Size = new Size(105, 34), AutoSize = true
            };
            buttons.Controls.Add(close);
            CancelButton = close;
            if (update != null)
            {
                var install = new Button
                {
                    Text = UiText.Install, DialogResult = DialogResult.OK, Size = new Size(130, 34), AutoSize = true
                };
                buttons.Controls.Add(install);
                AcceptButton = install;
            }
            layout.Controls.Add(buttons, 0, 4);
            ActiveControl = close;
        }

        private static string FormatNotes(string markdown)
        {
            if (string.IsNullOrWhiteSpace(markdown)) return UiText.NoNotes;
            var text = markdown.Replace("\r\n", "\n").Replace("\r", "\n");
            text = Regex.Replace(text, @"(?m)^\*\*Full Changelog\*\*: https://github\.com/.*$", "");
            text = Regex.Replace(text, @"(?m)^#{1,6} +", "");
            text = Regex.Replace(text, @"(?m)^[-*] +", "• ");
            return text.Replace("**", "").Replace("`", "").Trim().Replace("\n", Environment.NewLine);
        }
    }
}
