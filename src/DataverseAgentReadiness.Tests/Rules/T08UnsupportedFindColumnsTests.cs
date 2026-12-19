using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class T08UnsupportedFindColumnsTests
    {
        private readonly T08UnsupportedFindColumns rule = new T08UnsupportedFindColumns();

        [TestMethod]
        [DataRow(ColumnKind.Decimal, true)]
        [DataRow(ColumnKind.DateTime, true)]
        [DataRow(ColumnKind.Boolean, true)]
        [DataRow(ColumnKind.Text, false)]
        [DataRow(ColumnKind.MultilineText, false)]
        [DataRow(ColumnKind.Lookup, false)]
        [DataRow(ColumnKind.Choice, false)]
        [DataRow(ColumnKind.State, false)]
        [DataRow(ColumnKind.Status, false)]
        [DataRow(ColumnKind.Money, false)]
        public void FindColumnType_IsChecked(ColumnKind kind, bool isReported)
        {
            var table = new TableInfo
            {
                LogicalName = "cr123_project",
                Columns = { SampleTables.Column("cr123_value", "Value", kind) },
                QuickFind = new QuickFindInfo { Exists = true, FindColumns = { "cr123_value" } }
            };

            Assert.AreEqual(isReported, rule.Check(table) != null);
        }

        [TestMethod]
        public void IgnoredColumns_AreNamedInOneFinding()
        {
            var table = SampleTables.Project();
            table.QuickFind.FindColumns.Add("mam_amt_val");
            table.QuickFind.FindColumns.Add("createdon");

            StringAssert.Contains(rule.Check(table).Message, "mam_amt_val (Decimal), createdon (DateTime)");
        }

        [TestMethod]
        public void UnsupportedTypeInViewColumnsOnly_Passes()
        {
            Assert.IsNull(rule.Check(SampleTables.Project()));
        }
    }
}
