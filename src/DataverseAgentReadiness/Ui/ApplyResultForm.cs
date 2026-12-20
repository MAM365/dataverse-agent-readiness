using System.Drawing;
using System.Windows.Forms;

namespace DataverseAgentReadiness.Ui
{
    /// <summary>Shows what was written, skipped or refused, and the scores before and after.</summary>
    internal sealed class ApplyResultForm : Form
    {
        /// <summary>Creates the window.</summary>
        public ApplyResultForm(string result)
        {
            Text = "Result - " + Plugin.PluginName;
            ClientSize = new Size(700, 420);
            MinimumSize = new Size(420, 260);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;

            var btnClose = new Button { Name = "btnClose", Text = "Close", AutoSize = true, DialogResult = DialogResult.Cancel };
            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Bottom, Padding = new Padding(3), TabIndex = 0 };
            buttons.Controls.Add(btnClose);
            Controls.Add(new TextBox
            {
                Name = "txtResult", AccessibleName = "Result", Text = result, Dock = DockStyle.Fill, Multiline = true,
                ReadOnly = true, ScrollBars = ScrollBars.Vertical, MaxLength = 0, TabIndex = 1
            });
            Controls.Add(buttons);
            AcceptButton = btnClose;
            CancelButton = btnClose;
        }
    }
}
