using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;

namespace DataverseAgentReadiness.Tests
{
    /// <summary>
    /// Runs the real control and the real XrmToolBox worker against a fake Dataverse service.
    /// </summary>
    [TestClass]
    public class MainControlCancelTests
    {
        private const int TableCount = 200;

        private static readonly Guid SolutionId = Guid.NewGuid();
        private static readonly Guid[] TableIds = Enumerable.Range(0, TableCount).Select(i => Guid.NewGuid()).ToArray();

        private int tablesRead;

        [TestMethod]
        public void Cancel_StopsTheScanAndKeepsThePartialResult()
        {
            RunInUiThread(() =>
            {
                using (var form = new Form())
                using (var control = new MainControl())
                {
                    form.Controls.Add(control);
                    Assert.AreNotEqual(IntPtr.Zero, form.Handle);
                    control.CreateControl();
                    Assert.AreNotEqual(IntPtr.Zero, control.Handle);
                    control.UpdateConnection(CreateService(), null, string.Empty, null);

                    var toolbar = control.Controls.OfType<ToolStrip>().Single(t => !(t is StatusStrip));
                    var load = toolbar.Items["tsbLoadSolutions"];
                    var scan = toolbar.Items["tsbScan"];
                    var cancel = toolbar.Items["tsbCancel"];
                    var summary = (TextBox)control.Controls.Find("txtSummary", true).Single();
                    var solutions = (CheckedListBox)control.Controls.Find("lstSolutions", true).Single();

                    load.PerformClick();
                    PumpUntil(() => scan.Enabled);
                    Assert.IsFalse(cancel.Enabled);
                    Assert.IsFalse(toolbar.Items["tsbExport"].Enabled);

                    solutions.SetItemChecked(0, true);
                    Assert.AreEqual("Tables: " + TableCount + " of " + TableCount + " selected", control.Controls.Find("lblTables", true).Single().Text);
                    scan.PerformClick();
                    Assert.IsTrue(cancel.Enabled);
                    Assert.IsFalse(scan.Enabled);
                    PumpUntil(() => Volatile.Read(ref tablesRead) >= 3);

                    cancel.PerformClick();
                    Assert.IsFalse(cancel.Enabled);
                    cancel.PerformClick();
                    PumpUntil(() => scan.Enabled);

                    var readAtEnd = Volatile.Read(ref tablesRead);
                    Assert.IsTrue(readAtEnd < TableCount, "The scan was not stopped.");
                    StringAssert.Contains(summary.Text, "Tables collected: " + readAtEnd + " of " + TableCount + " (cancelled, partial result)");
                    StringAssert.Contains(summary.Text, "Dataverse search: not provisioned in this environment");
                    StringAssert.Contains(summary.Text, "T09 High");
                    Assert.AreEqual(readAtEnd, ((DataGridView)control.Controls.Find("gridTables", true).Single()).Rows.Count);
                    var status = control.Controls.OfType<StatusStrip>().Single().Items[0].Text;
                    StringAssert.Contains(status, "(partial: scan cancelled)");
                    StringAssert.Contains(status, "Potentially sensitive columns exposed to search: 0");
                    Assert.IsFalse(control.Controls.ContainsKey("informationPanel"), "The progress panel is still displayed.");
                    Assert.IsFalse(cancel.Enabled);
                    Assert.IsTrue(toolbar.Items["tsbExport"].Enabled);
                }
            });
        }

        private FakeOrganizationService CreateService()
        {
            return new FakeOrganizationService { OnQuery = AnswerQuery, OnExecute = AnswerTable };
        }

        private static IEnumerable<Entity> AnswerQuery(QueryExpression query)
        {
            switch (query.EntityName)
            {
                case "solution":
                    return new[] { new Entity("solution", SolutionId) { ["friendlyname"] = "Sample" } };
                case "solutioncomponent":
                    return TableIds.Select(id => new Entity("solutioncomponent") { ["objectid"] = id, ["solutionid"] = new EntityReference("solution", SolutionId) });
                case "organization":
                    return new[] { new Entity("organization") { ["name"] = "org", ["languagecode"] = 1033, ["isexternalsearchindexenabled"] = false } };
                default:
                    return new Entity[0];
            }
        }

        private OrganizationResponse AnswerTable(OrganizationRequest request)
        {
            if (request is RetrieveAllEntitiesRequest)
            {
                return new RetrieveAllEntitiesResponse
                {
                    Results = { ["EntityMetadata"] = TableIds.Select((id, i) => new EntityMetadata { MetadataId = id, LogicalName = "cr123_table" + i }).ToArray() }
                };
            }

            if (request is RetrieveProvisionedLanguagesRequest)
                return new RetrieveProvisionedLanguagesResponse { Results = { ["RetrieveProvisionedLanguages"] = new[] { 1033 } } };

            Thread.Sleep(20);
            var number = Interlocked.Increment(ref tablesRead);
            Assert.IsInstanceOfType(request, typeof(RetrieveEntityRequest));
            return new RetrieveEntityResponse { Results = { ["EntityMetadata"] = new EntityMetadata { LogicalName = "cr123_table" + number } } };
        }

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

        private static void RunInUiThread(Action action)
        {
            ExceptionDispatchInfo error = null;
            var thread = new Thread(() =>
            {
                try
                {
                    action();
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
