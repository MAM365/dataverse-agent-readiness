using System;
using System.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>T08: the Quick Find view has Find columns that Dataverse search ignores.</summary>
    public sealed class T08UnsupportedFindColumns : TableRule
    {
        /// <inheritdoc />
        public override string Id => "T08";

        /// <inheritdoc />
        public override Severity Severity => Severity.Low;

        // Money is not searchable, but Microsoft recommends adding currency columns so the currency symbol is returned:
        // https://learn.microsoft.com/power-platform/admin/configure-relevance-search-organization
        private static readonly ColumnKind[] AcceptedKinds =
        {
            ColumnKind.Text, ColumnKind.MultilineText, ColumnKind.Lookup, ColumnKind.Choice, ColumnKind.MultiChoice,
            ColumnKind.State, ColumnKind.Status, ColumnKind.Money
        };

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, RuleContext context)
        {
            var quickFind = table.QuickFind;
            if (quickFind == null || !quickFind.Exists || quickFind.Error != null) return null;

            var ignored = table.Columns
                .Where(c => quickFind.FindColumns.Contains(c.LogicalName, StringComparer.OrdinalIgnoreCase) && !AcceptedKinds.Contains(c.Kind))
                .Select(c => c.LogicalName + " (" + c.Kind + ")")
                .ToList();

            return ignored.Count == 0
                ? null
                : CreateFinding(table, "Dataverse search ignores these Find columns: " + string.Join(", ", ignored) + ".", "Use text, lookup or choice columns as Find columns.", Fixability.Manual);
        }
    }
}
