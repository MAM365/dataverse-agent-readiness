using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Scoring;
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
