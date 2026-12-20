using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Fix;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Scoring;
using DataverseAgentReadiness.Settings;
using DataverseAgentReadiness.Tests.Fixtures;
using DataverseAgentReadiness.Ui;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Ui
{
    [TestClass]
    public class PanelTests
    {
        [TestMethod]
        public void Results_ShowScoreCounterAndFindingsOfTheSelectedTable()
        {
            RunInForm(new ResultsPanel(), panel =>
            {
                var scan = new ScanResult { SearchStatus = SampleTables.SearchStatus, Tables = { SampleTables.Account(), SampleTables.Project() } };
                new RuleEngine(new RuleSettings()).Evaluate(scan);
                new ScoreCalculator(new RuleSettings()).Calculate(scan);

                panel.ShowScan(scan);

                Assert.AreEqual("Environment score: 18 / 100 - Not ready", Find(panel, "lblScore").Text);
                Assert.AreEqual("Potentially sensitive columns exposed to search: 3", Find(panel, "lblSensitive").Text);
                Assert.IsTrue(Find(panel, "lblSensitive").Visible);
                Assert.AreEqual("Potentially sensitive columns in Quick Find on non-indexed tables: 0", Find(panel, "lblSensitiveNotIndexed").Text);
                Assert.AreSame(scan, panel.Scan);
                var tables = (DataGridView)Find(panel, "gridTables");
                var findings = (DataGridView)Find(panel, "gridFindings");
                Assert.AreEqual("mam_prj1", tables.Rows[0].Cells[1].Value);
                Assert.AreEqual(14, findings.Rows.Count);

                tables.Rows[1].Selected = true;
                Assert.AreEqual(3, findings.Rows.Count);
                Assert.IsTrue(findings.Rows.Cast<DataGridViewRow>().All(r => "C06".Equals(r.Cells[0].Value)));

                panel.ShowMessage("Hello");
                Assert.AreEqual(0, tables.Rows.Count);
                Assert.AreEqual(0, findings.Rows.Count);
                Assert.IsFalse(Find(panel, "lblSensitive").Visible);
                Assert.IsNull(panel.Scan);
            });
        }

        [TestMethod]
        public void Scope_TickingAGroupOrATableChangesTheSelection()
        {
            RunInForm(new ScopePanel(), panel =>
            {
                var solution = new SolutionInfo { Id = Guid.NewGuid(), FriendlyName = "Samples" };
                var tables = new[] { "mam_a", "mam_b" }.Select(n => new TableSummary { MetadataId = Guid.NewGuid(), LogicalName = n }).ToList();
                panel.SetScope(new ScopeData
                {
                    Solutions = { solution },
                    Tables = tables,
                    TableIdsBySolution = { [solution.Id] = new HashSet<Guid>(tables.Select(t => t.MetadataId)) }
                });
                Assert.AreEqual(0, panel.GetSelectedTableIds().Count);

                var solutions = (CheckedListBox)Find(panel, "lstSolutions");
                solutions.SetItemChecked(0, true);
                var group = ((TreeView)Find(panel, "treeTables")).Nodes[0];
                Assert.IsTrue(group.Checked);
                Assert.AreEqual(2, panel.GetSelectedTableIds().Count);

                group.Nodes[0].Checked = false;
                Assert.IsFalse(group.Checked);
                Assert.AreEqual(tables[1].MetadataId, panel.GetSelectedTableIds().Single());

                group.Checked = true;
                Assert.AreEqual(2, panel.GetSelectedTableIds().Count);

                solutions.SetItemChecked(0, false);
                Assert.AreEqual(0, panel.GetSelectedTableIds().Count);
            });
        }

        [TestMethod]
        public void Scope_TicksTheRememberedSolutions()
        {
            RunInForm(new ScopePanel(), panel =>
            {
                panel.SetScope(new ScopeData { Solutions = { new SolutionInfo { UniqueName = "A" }, new SolutionInfo { UniqueName = "B" } } });
                panel.TickSolutions(new[] { "B", "Deleted" });

                Assert.AreEqual("B", panel.TickedSolutions.Single());
            });
        }

        [TestMethod]
        public void Settings_SavesValidChangesOnly()
        {
            RunInForm(new Panel(), panel =>
            {
                using (var form = new SettingsForm(new RuleSettings { MinimumTableDescriptionLength = 45 }) { StartPosition = FormStartPosition.Manual, Left = -3000 })
                {
                    form.Show();
                    var threshold = (NumericUpDown)Find(form, "numTable");
                    Assert.AreEqual(45, threshold.Value);

                    Find(form, "txtSensitive").Text = "two words";
                    ((Button)Find(form, "btnSave")).PerformClick();
                    Assert.IsNull(form.Rules);
                    StringAssert.Contains(Find(form, "lblError").Text, "two words");

                    ((Button)Find(form, "btnDefaults")).PerformClick();
                    Assert.AreEqual(30, threshold.Value);
                    Find(form, "txtSensitive").Text = "email\r\nsalaire";
                    ((Button)Find(form, "btnSave")).PerformClick();
                    CollectionAssert.AreEqual(new[] { "email", "salaire" }, form.Rules.SensitiveWords.ToArray());
                    Assert.AreEqual(DialogResult.OK, form.DialogResult);
                }
            });
        }

        [TestMethod]
        public void Fix_NothingIsTickedAndExistingTextIsNeverSelectedInBulk()
        {
            RunInForm(new FixPanel(), panel =>
            {
                panel.ShowScan(CreateFixScan());
                var grid = (DataGridView)Find(panel, "gridFix");
                Assert.AreEqual(6, grid.Rows.Count);
                Assert.IsTrue(grid.Rows.Cast<DataGridViewRow>().All(r => Equals(r.Cells[0].Value, false) && Equals(r.Cells[8].Value, false)));
                Assert.IsFalse(Find(panel, "btnGenerate").Enabled);

                ((Button)Find(panel, "btnSelectEmpty")).PerformClick();
                Assert.AreEqual(4, panel.SelectedItems.Count);
                Assert.IsTrue(panel.SelectedItems.All(i => i.State == FixState.Empty));

                var blocked = grid.Rows[5];
                Assert.AreEqual("Cannot update: managed", blocked.Cells[1].Value);
                Assert.IsTrue(blocked.Cells[0].ReadOnly && blocked.Cells[6].ReadOnly && blocked.Cells[8].ReadOnly);

                grid.Rows[4].Cells[0].Value = true;
                Assert.AreEqual("Replaces existing text", grid.Rows[4].Cells[1].Value);
                Assert.AreEqual(5, panel.SelectedItems.Count);
            });
        }

        [TestMethod]
        public void Fix_SuggestionsMustBeAcceptedOneByOneWhenTheyReplaceText()
        {
            RunInForm(new FixPanel(), panel =>
            {
                panel.ShowScan(CreateFixScan());
                var grid = (DataGridView)Find(panel, "gridFix");
                var items = grid.Rows.Cast<DataGridViewRow>().Select(r => (FixItem)r.Tag).ToList();
                Assert.IsTrue(grid.Rows[0].Cells[8].ReadOnly, "Nothing to accept yet.");

                panel.ShowSuggestions(items.Take(5).ToDictionary(i => i, i => "Suggested"));
                Assert.IsTrue(panel.HasSuggestions);
                Assert.IsFalse(items.Any(i => i.IsAccepted));

                ((Button)Find(panel, "btnAcceptNew")).PerformClick();
                Assert.AreEqual(4, items.Count(i => i.IsAccepted));
                Assert.IsFalse(items[4].IsAccepted);

                grid.Rows[4].Cells[8].Value = true;
                Assert.IsTrue(items[4].IsAccepted);

                grid.Rows[0].Cells[6].Value = " Edited ";
                Assert.AreEqual("Edited", items[0].ProposedText);
                Assert.IsTrue(items[0].IsAccepted);
                grid.Rows[0].Cells[6].Value = null;
                Assert.IsFalse(items[0].IsAccepted);
                Assert.AreEqual(false, grid.Rows[0].Cells[8].Value);

                panel.ShowSuggestions(new Dictionary<FixItem, string> { [items[1]] = "New suggestion" });
                Assert.IsFalse(items[1].IsAccepted, "A new suggestion must be accepted again.");
            });
        }

        [TestMethod]
        public void Fix_ChangingTheLanguageAsksBeforeRemovingSuggestions()
        {
            RunInForm(new FixPanel(), panel =>
            {
                panel.ShowScan(CreateFixScan());
                var language = (ComboBox)Find(panel, "cmbLanguage");
                var grid = (DataGridView)Find(panel, "gridFix");
                Assert.AreEqual(2, language.Items.Count);
                Assert.AreEqual(1033, panel.LanguageCode);
                panel.ShowSuggestions(new Dictionary<FixItem, string> { [(FixItem)grid.Rows[0].Tag] = "Suggested" });

                var answer = false;
                panel.Confirm = question => answer;
                language.SelectedValue = 1036;
                Assert.AreEqual(1033, panel.LanguageCode);
                Assert.AreEqual(1033, language.SelectedValue);
                Assert.IsTrue(panel.HasSuggestions);

                answer = true;
                language.SelectedValue = 1036;
                Assert.AreEqual(1036, panel.LanguageCode);
                Assert.IsFalse(panel.HasSuggestions);
                Assert.IsFalse(grid.Rows.Cast<DataGridViewRow>().Any(r => Equals(r.Cells[1].Value, "Replaces existing text")));
            });
        }

        [TestMethod]
        public void Settings_NeverShowTheSavedKey()
        {
            RunInForm(new Panel(), panel =>
            {
                var saved = new AiSettings { Endpoint = "https://contoso.openai.azure.com", Model = "m", ProtectedKey = SecretProtector.Protect("my-secret-key") };
                using (var form = new SettingsForm(new RuleSettings(), saved) { StartPosition = FormStartPosition.Manual, Left = -3000 })
                {
                    form.Show();
                    Assert.AreEqual(string.Empty, Find(form, "txtKey").Text);
                    StringAssert.Contains(Find(form, "lblKey").Text, "A key is saved");

                    Find(form, "txtEndpoint").Text = "https://fabrikam.openai.azure.com";
                    ((Button)Find(form, "btnSave")).PerformClick();
                    Assert.IsNull(form.Rules);
                    StringAssert.Contains(Find(form, "lblError").Text, "API key");
                    Assert.AreEqual("AI", ((TabControl)Find(form, "tabs")).SelectedTab.Text);

                    Find(form, "txtEndpoint").Text = "https://contoso.openai.azure.com";
                    ((Button)Find(form, "btnSave")).PerformClick();
                    Assert.AreEqual(saved.ProtectedKey, form.Ai.ProtectedKey);
                }

                using (var form = new SettingsForm(new RuleSettings(), saved) { StartPosition = FormStartPosition.Manual, Left = -3000 })
                {
                    form.Show();
                    Find(form, "txtEndpoint").Text = Find(form, "txtModel").Text = string.Empty;
                    ((Button)Find(form, "btnSave")).PerformClick();
                    Assert.IsNotNull(form.Rules);
                    Assert.IsNull(form.Ai);
                }
            });
        }

        [TestMethod]
        public void Settings_GeminiPreset_FillsTheAddressButNotTheModel()
        {
            RunInForm(new Panel(), panel =>
            {
                using (var form = new SettingsForm(new RuleSettings()) { StartPosition = FormStartPosition.Manual, Left = -3000 })
                {
                    form.Show();
                    ((TabControl)Find(form, "tabs")).SelectedIndex = 7;
                    var preset = (Button)Find(form, "btnGemini");
                    Assert.IsFalse(preset.Enabled);

                    ((ComboBox)Find(form, "cmbProvider")).SelectedIndex = (int)AiProvider.Custom;
                    preset.PerformClick();
                    Assert.AreEqual(AiSettings.GeminiEndpoint, Find(form, "txtEndpoint").Text);
                    Assert.AreEqual(string.Empty, Find(form, "txtModel").Text);

                    Find(form, "txtKey").Text = "my-secret-key";
                    ((Button)Find(form, "btnSave")).PerformClick();
                    StringAssert.Contains(Find(form, "lblError").Text, "enter the model name");

                    Find(form, "txtModel").Text = "some-model";
                    ((Button)Find(form, "btnSave")).PerformClick();
                    Assert.AreEqual(AiProvider.Custom, form.Ai.Provider);
                    Assert.AreEqual("my-secret-key", SecretProtector.Unprotect(form.Ai.ProtectedKey));
                }
            });
        }

        /// <summary>Four empty descriptions, one existing and one that cannot be updated.</summary>
        private static ScanResult CreateFixScan()
        {
            var table = SampleTables.Project();
            var described = table.Columns.First(c => c.LogicalName == "mam_stat");
            described.Description = SampleTables.Text("Stat");
            described.Descriptions = new[] { SampleTables.Text("Stat") };
            table.Columns.First(c => c.LogicalName == "mam_iban").IsManaged = true;

            var scan = new ScanResult { Environment = new EnvironmentInfo { BaseLanguageCode = 1033, LanguageCodes = new[] { 1036, 1033 } }, Tables = { table } };
            new RuleEngine(new RuleSettings()).Evaluate(scan);
            return scan;
        }

        private static Control Find(Control parent, string name) => parent.Controls.Find(name, true).Single();

        private static void RunInForm<T>(T panel, Action<T> action) where T : Control
        {
            ExceptionDispatchInfo error = null;
            var thread = new Thread(() =>
            {
                try
                {
                    using (var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Left = -3000 })
                    {
                        form.Controls.Add(panel);
                        form.Show();
                        action(panel);
                    }
                }
                catch (Exception ex)
                {
                    error = ExceptionDispatchInfo.Capture(ex);
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            error?.Throw();
        }
    }
}
