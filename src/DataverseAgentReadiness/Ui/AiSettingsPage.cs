using System.Windows.Forms;
using DataverseAgentReadiness.Settings;

namespace DataverseAgentReadiness.Ui
{
    /// <summary>AI tab of the settings window. The saved key is never shown.</summary>
    internal sealed class AiSettingsPage : TabPage
    {
        private const string Help =
            "The key is encrypted for your Windows user and is never shown, exported or logged. It is only sent to the address above.\r\n"
            + "Azure OpenAI: use the deployment name. OpenAI: use the model name; the address is fixed. The model must support structured outputs.\r\n"
            + "To remove the saved key, clear the address and the model, then save. Restore defaults does not change this tab.";

        private readonly AiSettings saved;
        private readonly ComboBox cmbProvider = new ComboBox { Name = "cmbProvider", AccessibleName = "Provider", DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
        private readonly TextBox txtEndpoint = new TextBox { Name = "txtEndpoint", AccessibleName = "Azure OpenAI address", Width = 380 };
        private readonly TextBox txtModel = new TextBox { Name = "txtModel", AccessibleName = "Deployment or model name", Width = 200 };
        private readonly TextBox txtKey = new TextBox { Name = "txtKey", AccessibleName = "API key", Width = 380, UseSystemPasswordChar = true };
        private readonly Label lblKey = new Label { Name = "lblKey", AutoSize = true };
        private readonly NumericUpDown numTokens = new NumericUpDown
        {
            Name = "numTokens", AccessibleName = "Maximum tokens per answer", Minimum = AiSettings.LowestMaxTokens, Maximum = AiSettings.HighestMaxTokens, Increment = 500, Width = 80
        };

        public AiSettingsPage(AiSettings saved) : base("AI")
        {
            this.saved = saved;
            cmbProvider.Items.AddRange(new object[] { "Azure OpenAI", "OpenAI" });

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(6) };
            layout.ColumnStyles.Add(new ColumnStyle());
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (var control in new Control[] { cmbProvider, txtEndpoint, txtModel, txtKey })
                AddRow(layout, control.AccessibleName, control);
            AddRow(layout, string.Empty, lblKey);
            AddRow(layout, numTokens.AccessibleName, numTokens);

            var help = new Label { Text = Help, AutoSize = true, Margin = new Padding(3, 12, 3, 3) };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(help, 0, layout.RowStyles.Count - 1);
            layout.SetColumnSpan(help, 2);
            Controls.Add(layout);

            var settings = saved ?? new AiSettings();
            cmbProvider.SelectedIndexChanged += (sender, e) => txtEndpoint.Enabled = Provider == AiProvider.AzureOpenAi;
            cmbProvider.SelectedIndex = (int)settings.Provider;
            txtEndpoint.Text = settings.Endpoint;
            txtModel.Text = settings.Model;
            numTokens.Value = System.Math.Max(numTokens.Minimum, System.Math.Min(numTokens.Maximum, settings.MaxTokens));
            lblKey.Text = string.IsNullOrEmpty(settings.ProtectedKey) ? "No key is saved." : "A key is saved. Leave empty to keep it.";
        }

        private AiProvider Provider => (AiProvider)cmbProvider.SelectedIndex;

        /// <summary>Returns what is wrong, or null with the settings. The settings are null when AI is not set up.</summary>
        public string Read(out AiSettings settings)
        {
            settings = new AiSettings
            {
                Provider = Provider,
                Endpoint = Provider == AiProvider.AzureOpenAi ? txtEndpoint.Text.Trim() : null,
                Model = txtModel.Text.Trim(),
                MaxTokens = (int)numTokens.Value
            };
            var error = AiSettingsInput.Complete(settings, txtKey.Text, saved);
            if (string.IsNullOrEmpty(settings.ProtectedKey)) settings = null;
            return error;
        }

        private static void AddRow(TableLayoutPanel layout, string label, Control control)
        {
            layout.RowStyles.Add(new RowStyle());
            layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, layout.RowStyles.Count - 1);
            layout.Controls.Add(control, 1, layout.RowStyles.Count - 1);
        }
    }
}
