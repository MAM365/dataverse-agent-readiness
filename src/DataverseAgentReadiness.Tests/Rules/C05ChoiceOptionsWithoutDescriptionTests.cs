using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class C05ChoiceOptionsWithoutDescriptionTests
    {
        private readonly C05ChoiceOptionsWithoutDescription rule = new C05ChoiceOptionsWithoutDescription();

        private static ColumnInfo CreateColumn(ColumnKind kind, string firstDescription, string secondDescription)
        {
            var column = SampleTables.Column("cr123_stage", "Stage", kind);
            column.Options.Add(new ChoiceOptionInfo { Value = 1, Description = SampleTables.Text(firstDescription) });
            column.Options.Add(new ChoiceOptionInfo { Value = 2, Description = SampleTables.Text(secondDescription) });
            return column;
        }

        [TestMethod]
        [DataRow(ColumnKind.Choice)]
        [DataRow(ColumnKind.MultiChoice)]
        public void OptionWithoutDescription_IsReportedWithCount(ColumnKind kind)
        {
            var finding = rule.Check(CreateColumn(kind, "Work has started.", string.Empty));

            Assert.AreEqual(Severity.Low, finding.Severity);
            StringAssert.Contains(finding.Message, "1 of 2 options");
        }

        [TestMethod]
        public void AllOptionsDescribed_Passes()
        {
            Assert.IsNull(rule.Check(CreateColumn(ColumnKind.Choice, "Work has started.", "Work is finished.")));
        }

        [TestMethod]
        public void YesNoColumn_Passes()
        {
            Assert.IsNull(rule.Check(CreateColumn(ColumnKind.Boolean, string.Empty, string.Empty)));
        }
    }
}
