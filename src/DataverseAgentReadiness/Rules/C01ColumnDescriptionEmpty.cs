using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>C01: the column has no description.</summary>
    public sealed class C01ColumnDescriptionEmpty : ColumnRule
    {
        /// <inheritdoc />
        public override string Id => "C01";

        /// <inheritdoc />
        public override Severity Severity => Severity.Medium;

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, ColumnInfo column, RuleContext context)
        {
            return column.Description.IsEmpty
                ? CreateFinding(table, column, "The column has no description.", "Describe what the column contains, with its unit or format.", Fixability.Ai)
                : null;
        }
    }
}
