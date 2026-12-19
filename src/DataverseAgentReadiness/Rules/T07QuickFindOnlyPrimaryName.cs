using System;
using System.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>T07: the Quick Find view has no Find column other than the primary name. Tables without a readable Quick Find view are skipped.</summary>
    public sealed class T07QuickFindOnlyPrimaryName : TableRule
    {
        /// <inheritdoc />
        public override string Id => "T07";

        /// <inheritdoc />
        public override Severity Severity => Severity.Medium;

        /// <inheritdoc />
        public override bool AppliesToMicrosoftTables => true;

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, RuleContext context)
        {
            var quickFind = table.QuickFind;
            if (quickFind == null || !quickFind.Exists || quickFind.Error != null) return null;
            if (quickFind.FindColumns.Any(c => !string.Equals(c, table.PrimaryNameAttribute, StringComparison.OrdinalIgnoreCase))) return null;

            return CreateFinding(table, "The Quick Find view searches no column other than the primary name.", "Add the columns users search by to the Find columns of the Quick Find view.", Fixability.Manual);
        }
    }
}
