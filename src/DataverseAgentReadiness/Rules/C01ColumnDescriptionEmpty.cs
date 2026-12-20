using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>C01: the column has no description. High when an agent uses the table as knowledge, because the agent relies on descriptions.</summary>
    public sealed class C01ColumnDescriptionEmpty : ColumnRule
    {
        /// <inheritdoc />
        public override string Id => "C01";

        /// <inheritdoc />
        public override Severity Severity => Severity.Medium;

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, ColumnInfo column, RuleContext context)
        {
            if (!column.Description.IsEmpty) return null;

            var finding = CreateFinding(table, column, "The column has no description.", "Describe what the column contains, with its unit or format.", Fixability.Ai);
            if (context.IsUsedAsKnowledge(table)) finding.Severity = Severity.High;
            return finding;
        }
    }
}
