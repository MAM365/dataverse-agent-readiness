using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class C04AmbiguousValueWithoutDescriptionTests
    {
        private readonly C04AmbiguousValueWithoutDescription rule = new C04AmbiguousValueWithoutDescription();

        [TestMethod]
        public void RealTable_ReportsAmountAndReferenceCode()
        {
            CollectionAssert.AreEqual(new[] { "mam_amt_val", "mam_ref_code" }, rule.CheckColumns(SampleTables.Project()));
        }

        [TestMethod]
        [DataRow("cr123_Total", ColumnKind.WholeNumber, true)]
        [DataRow("cr123_Total", ColumnKind.Money, true)]
        [DataRow("cr123_Total", ColumnKind.Float, true)]
        [DataRow("cr123_CustomerID", ColumnKind.Text, true)]
        [DataRow("cr123_InvoiceNumber", ColumnKind.Text, true)]
        [DataRow("cr123_CustomerID", ColumnKind.Lookup, false)]
        [DataRow("cr123_Width", ColumnKind.Text, false)]
        [DataRow("cr123_Preference", ColumnKind.Text, false)]
        public void ColumnWithoutDescription_IsCheckedByTypeAndName(string schemaName, ColumnKind kind, bool isReported)
        {
            Assert.AreEqual(isReported, rule.Check(SampleTables.Column(schemaName, "Label", kind)) != null);
        }

        [TestMethod]
        public void DescribedColumn_Passes()
        {
            var column = SampleTables.Column("cr123_total", "Total", ColumnKind.Money);
            column.Description = SampleTables.Text("Total amount in euros, VAT excluded.");

            Assert.IsNull(rule.Check(column));
        }
    }
}
