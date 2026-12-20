using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using DataverseAgentReadiness.Fix;
using DataverseAgentReadiness.Tests.Fixtures;
using DataverseAgentReadiness.Ui;
using Microsoft.Crm.Sdk.Messages;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;

namespace DataverseAgentReadiness.Tests
{
    /// <summary>Scans, accepts a suggestion and writes it, with the real control against a simulated environment.</summary>
    [TestClass]
    public class ApplyFlowTests
    {
        private static readonly Guid TableId = Guid.NewGuid();
        private static readonly Guid OtherTableId = Guid.NewGuid();
        private static readonly Guid SolutionId = Guid.NewGuid();

        [TestMethod]
        public void OneColumn_IsWrittenOnlyAfterTheConfirmation()
        {
            Run((control, store) =>
            {
                var fix = (FixPanel)Find(control, "fixPanel");
                var grid = (DataGridView)Find(control, "gridFix");
                var apply = (Button)Find(control, "btnApply");
                var items = GetItems(grid);
                fix.ShowSuggestions(items.ToDictionary(i => i, i => "A description that is long enough for an agent."));
                Assert.IsFalse(apply.Enabled, "Nothing is accepted yet.");
                grid.Rows.Cast<DataGridViewRow>().Single(r => ((FixItem)r.Tag).Column?.LogicalName == "mam_iban").Cells[8].Value = true;
                Assert.IsTrue(apply.Enabled);

                var confirmations = 0;
                control.ShowWindow = form =>
                {
                    confirmations++;
                    Assert.AreEqual("btnCancel", ((Button)form.AcceptButton).Name);
                    var solutions = ((ComboBox)Find(form, "cmbSolution")).Items.Cast<Model.SolutionInfo>().Select(s => s.UniqueName).ToArray();
                    CollectionAssert.AreEqual(new[] { "Samples" }, solutions, "Managed and Default solutions are not offered.");
                    Assert.AreEqual("Samples", ((ApplyForm)form).SolutionUniqueName);
                    Assert.AreEqual(string.Empty, Find(form, "lblSolution").Text);
                    Assert.AreEqual("mam_prj1.mam_iban\r\n  Old: (empty)\r\n  New: A description that is long enough for an agent.", Find(form, "txtChanges").Text);
                    return DialogResult.Cancel;
                };
                store.Requests.Clear();
                apply.PerformClick();
                Assert.AreEqual(1, confirmations);
                Assert.AreEqual(0, store.Requests.Count, "Nothing is sent when the user cancels.");

                string result = null;
                control.ShowWindow = form =>
                {
                    if (form is ApplyForm) return DialogResult.OK;

                    result = Find(form, "txtResult").Text;
                    return DialogResult.Cancel;
                };
                apply.PerformClick();
                PumpUntil(() => result != null);

                Assert.AreEqual(2, store.Writes.Count());
                Assert.AreEqual("Samples", store.Requests.OfType<UpdateAttributeRequest>().Single().SolutionUniqueName);
                StringAssert.Contains(store.Requests.OfType<PublishXmlRequest>().Single().ParameterXml, "<entity>mam_prj1</entity>");
                StringAssert.StartsWith(result, "Updated and published: 1\r\n");
                StringAssert.Matches(result, new Regex(@"mam_prj1: \d+ -> \d+"));

                // The written one is gone; the other suggestions stay but must be accepted again.
                var left = GetItems(grid);
                Assert.AreEqual(items.Count - 1, left.Count);
                Assert.IsTrue(left.All(i => i.ProposedText.Length > 0 && !i.IsAccepted));
                Assert.IsFalse(apply.Enabled);
            });
        }

        [TestMethod]
        public void FailedPublication_CanBeRetried()
        {
            Run((control, store) =>
            {
                var fix = (FixPanel)Find(control, "fixPanel");
                var publish = (Button)Find(control, "btnPublish");
                var table = GetItems((DataGridView)Find(control, "gridFix")).Single(i => i.Column == null && i.Table.LogicalName == "mam_prj1");
                fix.ShowSuggestions(new Dictionary<FixItem, string> { [table] = "Projects of the customers." });
                ((Button)Find(control, "btnAcceptNew")).PerformClick();
                Assert.IsFalse(publish.Visible);

                var results = new List<string>();
                control.ShowWindow = form =>
                {
                    if (form is ApplyResultForm) results.Add(Find(form, "txtResult").Text);
                    return DialogResult.OK;
                };
                store.Before = r =>
                {
                    if (r is PublishXmlRequest) throw new InvalidOperationException("Busy");
                };
                ((Button)Find(control, "btnApply")).PerformClick();
                PumpUntil(() => results.Count == 1);
                StringAssert.Contains(results[0], "Saved, but publishing failed: Busy");
                Assert.IsTrue(publish.Visible);

                store.Before = r => { };
                fix.Confirm = question => false;
                var count = store.Requests.Count;
                publish.PerformClick();
                Assert.AreEqual(count, store.Requests.Count);

                fix.Confirm = question => true;
                publish.PerformClick();
                PumpUntil(() => results.Count == 2);
                StringAssert.StartsWith(results[1], "Updated and published: 1");
                Assert.IsFalse(publish.Visible);
                Assert.AreEqual(1, store.Requests.OfType<UpdateEntityRequest>().Count());
            });
        }

        private static IList<FixItem> GetItems(DataGridView grid) => grid.Rows.Cast<DataGridViewRow>().Select(r => (FixItem)r.Tag).ToList();

        private static void Run(Action<MainControl, FakeMetadataStore> test)
        {
            ExceptionDispatchInfo error = null;
            var thread = new Thread(() =>
            {
                try
                {
                    RunInForm(test);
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

        /// <summary>Loads the solutions, scans the tables of the Samples solution and opens the Fix tab.</summary>
        private static void RunInForm(Action<MainControl, FakeMetadataStore> test)
        {
            var store = new FakeMetadataStore();
            store.AddTable("mam_prj1", TableId, new StringAttributeMetadata { LogicalName = "mam_iban", MaxLength = 34, DisplayName = new Microsoft.Xrm.Sdk.Label("IBAN", 1033) });
            store.AddTable("mam_other", OtherTableId);
            using (var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Left = -3000, Width = 1400, Height = 800 })
            using (var control = new MainControl { Dock = DockStyle.Fill })
            {
                form.Controls.Add(control);
                form.Show();
                control.UpdateConnection(new FakeOrganizationService { OnQuery = AnswerQuery, OnExecute = r => Answer(store, r) }, null, string.Empty, null);

                var toolbar = control.Controls.OfType<ToolStrip>().Single(t => !(t is StatusStrip));
                toolbar.Items["tsbLoadSolutions"].PerformClick();
                PumpUntil(() => toolbar.Items["tsbScan"].Enabled);
                var solutions = (CheckedListBox)Find(control, "lstSolutions");
                for (var i = 0; i < solutions.Items.Count; i++)
                    solutions.SetItemChecked(i, ((Model.SolutionInfo)solutions.Items[i]).UniqueName == "Samples");
                toolbar.Items["tsbScan"].PerformClick();
                PumpUntil(() => toolbar.Items["tsbExport"].Enabled);
                ((TabControl)Find(control, "tabs")).SelectedIndex = 1;
                Assert.IsFalse(Find(control, "btnApply").Enabled);
                test(control, store);
            }
        }

        private static IEnumerable<Entity> AnswerQuery(QueryExpression query)
        {
            switch (query.EntityName)
            {
                case "solution":
                    return new[] { CreateSolution("Default", Guid.NewGuid(), false), CreateSolution("Isv", Guid.NewGuid(), true), CreateSolution("Samples", SolutionId, false) };
                case "solutioncomponent":
                    return new[] { TableId, OtherTableId }.Select(id => new Entity("solutioncomponent") { ["objectid"] = id, ["solutionid"] = new EntityReference("solution", SolutionId) });
                case "organization":
                    return new[] { new Entity("organization") { ["name"] = "org", ["languagecode"] = 1033, ["isexternalsearchindexenabled"] = false } };
                default:
                    return new Entity[0];
            }
        }

        private static Entity CreateSolution(string name, Guid id, bool isManaged)
        {
            return new Entity("solution", id) { ["friendlyname"] = name, ["uniquename"] = name, ["ismanaged"] = isManaged };
        }

        private static OrganizationResponse Answer(FakeMetadataStore store, OrganizationRequest request)
        {
            if (request is RetrieveProvisionedLanguagesRequest)
                return new RetrieveProvisionedLanguagesResponse { Results = { ["RetrieveProvisionedLanguages"] = new[] { 1033 } } };
            if (request is RetrieveAllEntitiesRequest)
                return new RetrieveAllEntitiesResponse { Results = { ["EntityMetadata"] = new[] { store.Get<EntityMetadata>("mam_prj1"), store.Get<EntityMetadata>("mam_other") } } };

            return store.Execute(request);
        }

        private static Control Find(Control parent, string name) => parent.Controls.Find(name, true).Single();

        private static void PumpUntil(Func<bool> condition)
        {
            var stopwatch = Stopwatch.StartNew();
            while (!condition())
            {
                if (stopwatch.Elapsed > TimeSpan.FromSeconds(30)) Assert.Fail("Timed out.");
                Application.DoEvents();
                Thread.Sleep(5);
            }
        }
    }
}
