using System.Drawing;
using System.Windows.Forms;

namespace DataverseAgentReadiness.Ui
{
    /// <summary>Shows exactly what is sent to the AI provider, and asks for the agreement of the user before the first call.</summary>
    internal sealed class PreviewForm : Form
    {
        private const string Explanation =
            "Sent: names, types, lookup targets, choice labels and existing descriptions of the tables and columns below.\r\n"
            + "Never sent: record data, the name or address of the environment, agent names, user names.";

        /// <summary>Creates the window.</summary>
        /// <param name="preview">Text of the requests.</param>
        /// <param name="canSend">True to offer to send the requests; false to only show them.</param>
        public PreviewForm(string preview, bool canSend)
        {
            Text = "What is sent to the AI provider - " + Plugin.PluginName;
            ClientSize = new Size(760, 560);
            MinimumSize = new Size(480, 360);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;

            var btnSend = new Button { Name = "btnSend", Text = "Send", AutoSize = true, DialogResult = DialogResult.OK, Visible = canSend };
            var btnClose = new Button { Name = "btnClose", Text = canSend ? "Cancel" : "Close", AutoSize = true, DialogResult = DialogResult.Cancel };
            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Bottom, Padding = new Padding(3), TabIndex = 0 };
            buttons.Controls.AddRange(new Control[] { btnSend, btnClose });

            var txtPreview = new TextBox
            {
                Name = "txtPreview", AccessibleName = "Requests", Text = preview, Dock = DockStyle.Fill, Font = new Font("Consolas", 9F), Multiline = true,
                ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = true, MaxLength = 0, TabIndex = 1
            };

            Controls.Add(txtPreview);
            Controls.Add(buttons);
            Controls.Add(new Label { Name = "lblExplanation", Text = Explanation, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(6) });
            CancelButton = btnClose;
        }
    }
}
