using System.Linq;
using DataverseAgentReadiness.Fix;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Fix
{
    [TestClass]
    public class FixItemBuilderTests
    {
        [TestMethod]
        public void Samples_ListEachDescriptionOnce()
        {
            var items = FixItemBuilder.Build(Scan(SampleTables.Project()), 1033);

            Assert.AreEqual(6, items.Count);
            Assert.IsNull(items[0].Column);
            Assert.AreEqual("T01", items[0].RuleIds);
            Assert.AreEqual("C01, C04", items.Single(i => i.Column?.LogicalName == "mam_amt_val").RuleIds);
            Assert.IsTrue(items.All(i => i.State == FixState.Empty && !i.IsSelected && !i.IsAccepted && i.ProposedText.Length == 0));
        }

        [TestMethod]
        public void EmptyDescriptions_ComeFirstAndBlockedOnesLast()
        {
            var table = SampleTables.Project();
            var described = table.Columns.First(c => c.LogicalName == "mam_amt_val");
            described.Description = SampleTables.Text("Amount");
            described.Descriptions = new[] { SampleTables.Text("Amount") };
            table.Columns.First(c => c.LogicalName == "mam_iban").IsManaged = true;
            table.IsCustomizable = false;

            var items = FixItemBuilder.Build(Scan(table), 1033);

            CollectionAssert.AreEqual(new[] { 0, 0, 0, 1, 2, 2 }, items.Select(i => (int)i.State).ToArray());
            Assert.AreEqual("Amount", items[3].CurrentText);
            Assert.AreEqual("not customizable", items[4].BlockedReason);
            Assert.AreEqual("managed", items[5].BlockedReason);
        }

        [TestMethod]
        public void CurrentText_IsTheOneOfTheLanguageToWrite()
        {
            // Empty for a French user, but described in English: writing English replaces text, writing French does not.
            var table = SampleTables.Project();
            table.Descriptions = new[] { SampleTables.Text("Customer projects") };

            Assert.AreEqual(FixState.ReplacesText, FixItemBuilder.Build(Scan(table), 1033).Single(i => i.Column == null).State);
            Assert.AreEqual(FixState.Empty, FixItemBuilder.Build(Scan(table), 1036).Single(i => i.Column == null).State);
        }

        [TestMethod]
        public void ManagedComponents_AreNotReportedAsAiFixable()
        {
            var table = SampleTables.Project();
            table.IsManaged = true;
            foreach (var column in table.Columns) column.IsManaged = true;

            Assert.IsFalse(Scan(table).Findings.Any(f => f.Fixability == Fixability.Ai));
        }

        private static ScanResult Scan(TableInfo table)
        {
            var scan = new ScanResult { Tables = { table } };
            new RuleEngine(new RuleSettings()).Evaluate(scan);
            return scan;
        }
    }
}
