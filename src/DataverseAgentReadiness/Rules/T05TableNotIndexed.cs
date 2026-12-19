using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>T05: Dataverse search is provisioned but does not index the table. Skipped when the table can never be indexed (T06).</summary>
    public sealed class T05TableNotIndexed : TableRule
    {
        /// <inheritdoc />
        public override string Id => "T05";

        /// <inheritdoc />
        public override Severity Severity => Severity.Medium;

        /// <inheritdoc />
        public override bool AppliesToMicrosoftTables => true;

        /// <inheritdoc />
        public override string GetNotEvaluatedReason(RuleContext context)
        {
            return context.SearchStatus?.Status == SearchProvisioningStatus.Provisioned
                ? null
                : "Dataverse search is not provisioned, or its status is unknown.";
        }

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, RuleContext context)
        {
            if (table.CanEnableSyncToExternalSearchIndex == false || context.FindIndexedTable(table) != null) return null;

            return CreateFinding(table, "The table is not indexed by Dataverse search.", "If agents need this table, enable it for Dataverse search in the table properties.", Fixability.Manual);
        }
    }
}
