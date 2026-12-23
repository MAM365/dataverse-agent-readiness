using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>T04: change tracking is disabled; Dataverse search requires it. Skipped when the table can never be indexed (T06).</summary>
    public sealed class T04ChangeTrackingDisabled : TableRule
    {
        /// <inheritdoc />
        public override string Id => "T04";

        /// <inheritdoc />
        public override Severity Severity => Severity.High;

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, RuleContext context)
        {
            return table.ChangeTrackingEnabled == false && table.CanEnableSyncToExternalSearchIndex != false
                ? CreateFinding(table, "Change tracking is disabled, so Dataverse search cannot index the table.", "Enable change tracking in the table properties.", Fixability.Manual)
                : null;
        }
    }
}
