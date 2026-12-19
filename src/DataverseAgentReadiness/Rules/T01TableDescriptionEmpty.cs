using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>T01: the table has no description.</summary>
    public sealed class T01TableDescriptionEmpty : TableRule
    {
        /// <inheritdoc />
        public override string Id => "T01";

        /// <inheritdoc />
        public override Severity Severity => Severity.High;

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, RuleContext context)
        {
            return table.Description.IsEmpty
                ? CreateFinding(table, "The table has no description.", "Describe what one row represents and when to use the table.", Fixability.Ai)
                : null;
        }
    }
}
