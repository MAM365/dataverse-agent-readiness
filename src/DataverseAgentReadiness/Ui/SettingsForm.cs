using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Settings;

namespace DataverseAgentReadiness.Ui
{
    /// <summary>Window that edits the thresholds and lists of the rules, and the AI provider.</summary>
    internal sealed class SettingsForm : Form
    {
        private readonly NumericUpDown numTable = CreateThreshold("numTable", "Table description, minimum length (T02)");
        private readonly NumericUpDown numColumn = CreateThreshold("numColumn", "Column description, minimum length (C02)");
        private readonly NumericUpDown numKnowledge = CreateThreshold("numKnowledge", "Knowledge source description, minimum length (K01)");
        private readonly TextBox txtSensitive = CreateList("txtSensitive", "Sensitive words");
        private readonly TextBox txtCode = CreateList("txtCode", "Code words");
        private readonly TextBox txtPlaceholders = CreateList("txtPlaceholders", "Placeholder names");
        private readonly TextBox txtPrefixes = CreateList("txtPrefixes", "Microsoft prefixes");
        private readonly TextBox txtTables = CreateList("txtTables", "Microsoft tables");
        private readonly TextBox txtGenerated = CreateList("txtGenerated", "Default descriptions");
        private readonly TabControl tabs = new TabControl { Name = "tabs", Dock = DockStyle.Fill, Multiline = true, TabIndex = 0 };
        private readonly AiSettingsPage pageAi;
        private readonly Label lblError = new Label { Name = "lblError", AutoSize = true, ForeColor = Color.Firebrick, Dock = DockStyle.Fill, Padding = new Padding(3) };

        public SettingsForm(RuleSettings rules, AiSettings ai = null)
        {
            pageAi = new AiSettingsPage(ai);
            Text = "Settings - " + Plugin.PluginName;
            ClientSize = new Size(680, 420);
            MinimumSize = new Size(560, 380);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;

            tabs.TabPages.Add(CreateThresholdPage());
            tabs.TabPages.Add(CreateListPage(txtSensitive, "A column is potentially sensitive when its name contains one of these words (C06). Words of 4 letters or fewer must match a whole word. One per line."));
            tabs.TabPages.Add(CreateListPage(txtCode, "A text column whose name contains one of these whole words is treated as a code or reference (C04). One per line."));
            tabs.TabPages.Add(CreateListPage(txtPlaceholders, "Default names reported as technical (T03, C03). A trailing number is ignored. One per line."));
            tabs.TabPages.Add(CreateListPage(txtPrefixes, "Tables and columns with these prefixes are Microsoft components, in addition to the Microsoft publishers of the environment. One per line. Load the solutions again to refresh the table list."));
            tabs.TabPages.Add(CreateListPage(txtTables, "Logical names of Microsoft tables that are always checked by T05 and T07. One per line."));
            tabs.TabPages.Add(CreateListPage(txtGenerated, "A knowledge source description that starts with one of these texts is reported as a default text (K01). One per line. Add the text of other languages here."));
            tabs.TabPages.Add(pageAi);

            var btnDefaults = new Button { Name = "btnDefaults", Text = "Restore defaults", AutoSize = true, TabIndex = 0 };
            var btnSave = new Button { Name = "btnSave", Text = "Save", AutoSize = true, TabIndex = 1 };
            var btnCancel = new Button { Name = "btnCancel", Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel, TabIndex = 2 };
            btnDefaults.Click += (sender, e) => ShowRules(new RuleSettings());
            btnSave.Click += (sender, e) => Save();

            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, TabIndex = 1 };
            buttons.Controls.AddRange(new Control[] { btnDefaults, btnSave, btnCancel });

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(6) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle());
            layout.Controls.Add(tabs, 0, 0);
            layout.Controls.Add(lblError, 0, 1);
            layout.Controls.Add(buttons, 0, 2);
            Controls.Add(layout);
            CancelButton = btnCancel;

            ShowRules(rules);
        }

        /// <summary>The edited settings; null until the user saves valid ones.</summary>
        public RuleSettings Rules { get; private set; }

        /// <summary>The edited AI settings, with the encrypted key; null when AI is not set up.</summary>
        public AiSettings Ai { get; private set; }

        private void ShowRules(RuleSettings rules)
        {
            numTable.Value = rules.MinimumTableDescriptionLength;
            numColumn.Value = rules.MinimumColumnDescriptionLength;
            numKnowledge.Value = rules.MinimumKnowledgeDescriptionLength;
            ShowList(txtSensitive, rules.SensitiveWords);
            ShowList(txtCode, rules.CodeWords);
            ShowList(txtPlaceholders, rules.PlaceholderNames);
            ShowList(txtPrefixes, rules.MicrosoftPrefixes);
            ShowList(txtTables, rules.AlwaysIncludedMicrosoftTables);
            ShowList(txtGenerated, rules.GeneratedKnowledgeDescriptions);
            lblError.Text = string.Empty;
        }

        private void Save()
        {
            var rules = new RuleSettings
            {
                MinimumTableDescriptionLength = (int)numTable.Value,
                MinimumColumnDescriptionLength = (int)numColumn.Value,
                MinimumKnowledgeDescriptionLength = (int)numKnowledge.Value,
                SensitiveWords = RuleSettingsInput.ParseList(txtSensitive.Text),
                CodeWords = RuleSettingsInput.ParseList(txtCode.Text),
                PlaceholderNames = RuleSettingsInput.ParseList(txtPlaceholders.Text),
                MicrosoftPrefixes = RuleSettingsInput.ParseList(txtPrefixes.Text),
                AlwaysIncludedMicrosoftTables = RuleSettingsInput.ParseList(txtTables.Text),
                GeneratedKnowledgeDescriptions = RuleSettingsInput.ParseList(txtGenerated.Text)
            };

            var aiError = pageAi.Read(out var ai);
            var errors = RuleSettingsInput.Validate(rules).Concat(aiError == null ? new string[0] : new[] { aiError }).ToList();
            lblError.Text = string.Join(Environment.NewLine, errors);
            if (errors.Any())
            {
                if (errors[0] == aiError) tabs.SelectedTab = pageAi;
                return;
            }

            Rules = rules;
            Ai = ai;
            DialogResult = DialogResult.OK;
        }

        private TabPage CreateThresholdPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(6) };
            layout.ColumnStyles.Add(new ColumnStyle());
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (var threshold in new[] { numTable, numColumn, numKnowledge })
            {
                layout.RowStyles.Add(new RowStyle());
                layout.Controls.Add(new Label { Text = threshold.AccessibleName, AutoSize = true, Anchor = AnchorStyles.Left }, 0, layout.RowStyles.Count - 1);
                layout.Controls.Add(threshold, 1, layout.RowStyles.Count - 1);
            }

            var help = new Label { Text = "Number of characters. Shorter descriptions are reported. Changes apply to the next scan.", AutoSize = true, Margin = new Padding(3, 12, 3, 3) };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(help, 0, 3);
            layout.SetColumnSpan(help, 2);

            var page = new TabPage("Thresholds");
            page.Controls.Add(layout);
            return page;
        }

        private static TabPage CreateListPage(TextBox list, string help)
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(6) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(new Label { Text = help, AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(0, 0, 0, 6) }, 0, 0);
            layout.Controls.Add(list, 0, 1);

            var page = new TabPage(list.AccessibleName);
            page.Controls.Add(layout);
            return page;
        }

        private static NumericUpDown CreateThreshold(string name, string label)
        {
            return new NumericUpDown { Name = name, AccessibleName = label, Minimum = PluginSettings.LowestThreshold, Maximum = PluginSettings.HighestThreshold, Width = 70 };
        }

        private static TextBox CreateList(string name, string title)
        {
            return new TextBox { Name = name, AccessibleName = title, Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Both, WordWrap = false, Dock = DockStyle.Fill };
        }

        private static void ShowList(Control list, IEnumerable<string> values) => list.Text = string.Join(Environment.NewLine, values);
    }
}
