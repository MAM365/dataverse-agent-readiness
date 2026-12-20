using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DataverseAgentReadiness.Ai;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Fix;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Ui
{
    /// <summary>Last step before anything is written: environment, solution, and every old and new text. Cancel is the default button.</summary>
    internal sealed class ApplyForm : Form
    {
        private const string Warning =
            "Publishing a table also publishes the pending changes of other people on it.\r\n"
            + "Publishing can interfere with normal operation: in production, choose a quiet time.\r\n"
            + "There is no automatic undo: save the old texts first if you may need them.";

        private readonly ComboBox cmbSolution = new ComboBox { Name = "cmbSolution", AccessibleName = "Unmanaged solution", DropDownStyle = ComboBoxStyle.DropDownList, Width = 420 };
        private readonly Label lblSolution = new Label { Name = "lblSolution", AutoSize = true, ForeColor = Color.Firebrick, Margin = new Padding(3, 3, 3, 6) };
        private readonly Button btnApply = new Button { Name = "btnApply", Text = "Write and publish", AutoSize = true, DialogResult = DialogResult.OK, Enabled = false };

        /// <summary>Creates the window.</summary>
        /// <param name="environment">Name and address of the environment.</param>
        /// <param name="changes">Changes to confirm.</param>
        /// <param name="scope">Solutions of the environment and their tables.</param>
        /// <param name="tickedSolutions">Unique names of the scanned solutions; the only unmanaged one is proposed.</param>
        /// <param name="saveBackup">Saves the old and new texts and returns a message, or null when the user cancelled.</param>
        public ApplyForm(string environment, IList<DescriptionChange> changes, ScopeData scope, ICollection<string> tickedSolutions, Func<IWin32Window, string> saveBackup)
        {
            Text = "Write descriptions to Dataverse - " + Plugin.PluginName;
            ClientSize = new Size(760, 600);
            MinimumSize = new Size(560, 480);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;

            var header = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(6), TabIndex = 1 };
            header.Controls.Add(new Label { Name = "lblEnvironment", Text = "Environment: " + environment, AutoSize = true, Font = new Font(Font, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label
            {
                Name = "lblCounts", AutoSize = true, UseMnemonic = false, Margin = new Padding(3, 6, 3, 6),
                Text = ApplyFormatter.FormatCounts(changes) + "\r\nLanguage: " + PromptBuilder.GetLanguageName(changes[0].LanguageCode)
            });
            header.Controls.Add(new Label { Text = "Unmanaged solution that receives the changes:", AutoSize = true });
            header.Controls.Add(cmbSolution);
            header.Controls.Add(lblSolution);
            header.Controls.Add(new Label { Name = "lblWarning", Text = Warning, AutoSize = true });

            var btnBackup = new Button { Name = "btnBackup", Text = "Save old and new texts...", AutoSize = true };
            var lblBackup = new Label { Name = "lblBackup", AutoSize = true, UseMnemonic = false, Margin = new Padding(3, 8, 3, 3) };
            var btnCancel = new Button { Name = "btnCancel", Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Bottom, Padding = new Padding(3), TabIndex = 0 };
            buttons.Controls.AddRange(new Control[] { btnCancel, btnApply, btnBackup, lblBackup });

            Controls.Add(new TextBox
            {
                Name = "txtChanges", AccessibleName = "Changes", Text = ApplyFormatter.FormatChanges(changes), Dock = DockStyle.Fill, Multiline = true,
                ReadOnly = true, ScrollBars = ScrollBars.Vertical, MaxLength = 0, TabIndex = 2
            });
            Controls.Add(buttons);
            Controls.Add(header);
            AcceptButton = btnCancel;
            CancelButton = btnCancel;

            // The Default solution holds everything: a dedicated solution keeps the changes easy to find and to transport.
            foreach (var solution in scope.Solutions.Where(s => !s.IsManaged && s.UniqueName != "Default")) cmbSolution.Items.Add(solution);
            cmbSolution.SelectedIndexChanged += (sender, e) => ShowSolution(changes, scope);
            btnBackup.Click += (sender, e) => lblBackup.Text = saveBackup(this) ?? lblBackup.Text;

            var ticked = cmbSolution.Items.Cast<SolutionInfo>().Where(s => tickedSolutions.Contains(s.UniqueName)).ToList();
            if (ticked.Count == 1) cmbSolution.SelectedItem = ticked[0];
            else ShowSolution(changes, scope);
        }

        /// <summary>Unique name of the chosen solution; null when none is chosen.</summary>
        public string SolutionUniqueName => (cmbSolution.SelectedItem as SolutionInfo)?.UniqueName;

        private void ShowSolution(IList<DescriptionChange> changes, ScopeData scope)
        {
            var solution = cmbSolution.SelectedItem as SolutionInfo;
            btnApply.Enabled = solution != null;
            if (solution == null)
            {
                lblSolution.Text = cmbSolution.Items.Count == 0 ? "There is no unmanaged solution. Create one in Power Apps, then load the solutions again." : "Choose a solution.";
                return;
            }

            scope.TableIdsBySolution.TryGetValue(solution.Id, out var tableIds);
            var missing = changes.Where(c => tableIds == null || !tableIds.Contains(c.TableId)).Select(c => c.TableName).Distinct().ToList();
            lblSolution.Text = missing.Count == 0 ? string.Empty : "Not in this solution yet: " + string.Join(", ", missing) + ". Dataverse may add them to it.";
        }
    }
}
