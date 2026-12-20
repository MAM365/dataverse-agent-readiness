using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace DataverseAgentReadiness.Ui
{
    /// <summary>About box opened by XrmToolBox: author, version, GitHub and website links.</summary>
    internal sealed class AboutForm : Form
    {
        /// <summary>Version of the tool, as three numbers, e.g. "1.0.0".</summary>
        public static string Version => typeof(Plugin).Assembly.GetName().Version.ToString(3);

        /// <summary>Opens a link; replaced in tests.</summary>
        public Action<string> OpenLink { get; set; } = url => Process.Start(url);

        /// <summary>Creates the window.</summary>
        public AboutForm()
        {
            Text = "About - " + Plugin.PluginName;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;

            var layout = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(12), WrapContents = false
            };
            layout.Controls.Add(new Label { Name = "lblName", Text = Plugin.PluginName, AutoSize = true, Font = new Font(Font.FontFamily, 12, FontStyle.Bold) });
            layout.Controls.Add(new Label { Name = "lblVersion", Text = "Version " + Version, AutoSize = true });
            layout.Controls.Add(new Label { Name = "lblAuthor", Text = "By Mustapha Amrani. MIT license.", AutoSize = true });
            layout.Controls.Add(new Label { Name = "lblDescription", Text = Plugin.PluginDescription, AutoSize = true, MaximumSize = new Size(420, 0), Margin = new Padding(3, 9, 3, 9) });
            layout.Controls.Add(CreateLink("lnkGitHub", "Source code and documentation: ", ProjectLinks.GitHubUrl));
            layout.Controls.Add(CreateLink("lnkWebsite", "Blog: ", ProjectLinks.WebsiteUrl));
            layout.Controls.Add(new Label { Name = "lblTelemetry", Text = "No telemetry: the tool sends nothing about you or your use of it.", AutoSize = true, Margin = new Padding(3, 9, 3, 3) });

            var btnClose = new Button { Name = "btnClose", Text = "Close", AutoSize = true, DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Right };
            layout.Controls.Add(btnClose);
            Controls.Add(layout);
            AcceptButton = btnClose;
            CancelButton = btnClose;
        }

        private LinkLabel CreateLink(string name, string caption, string url)
        {
            var link = new LinkLabel { Name = name, Text = caption + url, AutoSize = true, AccessibleName = caption + url };
            link.LinkArea = new LinkArea(caption.Length, url.Length);
            link.LinkClicked += (sender, e) => OpenLink(url);
            return link;
        }
    }
}
