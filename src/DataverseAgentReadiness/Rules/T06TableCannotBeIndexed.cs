using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>T06: the table can never be indexed by Dataverse search.</summary>
    public sealed class T06TableCannotBeIndexed : TableRule
    {
        /// <inheritdoc />
        public override string Id => "T06";

        /// <inheritdoc />
        public override Severity Severity => Severity.Info;

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, RuleContext context)
        {
            return table.CanEnableSyncToExternalSearchIndex == false
                ? CreateFinding(table, "The table can never be indexed by Dataverse search.", "Do not plan this table as a search-based agent knowledge source.", Fixability.None)
                : null;
        }
    }
}
