using System;
using System.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>
    /// C06: a potentially sensitive column is in the search index, or in the Quick Find view that feeds it.
    /// The Quick Find view is ignored when the table can never be indexed.
    /// </summary>
    public sealed class C06SensitiveColumnSearchable : ColumnRule
    {
        /// <inheritdoc />
        public override string Id => "C06";

        /// <inheritdoc />
        public override Severity Severity => Severity.High;

        /// <inheritdoc />
        public override bool AppliesToAllReadableColumns => true;

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, ColumnInfo column, RuleContext context)
        {
            var exposure = FindExposure(table, column, context);
            if (exposure == null) return null;

            var word = NameMatcher.FindWord(column, context.Settings.SensitiveWords);
            if (!column.IsSecured && word == null) return null;

            var reason = column.IsSecured ? "column security is enabled" : "its name suggests \"" + word + "\"";
            return CreateFinding(table, column, "Potentially sensitive column (" + reason + ") " + exposure + ".",
                "Check that agents and users may search this data. If not, remove the column from the Quick Find view.", Fixability.Manual);
        }

        private static string FindExposure(TableInfo table, ColumnInfo column, RuleContext context)
        {
            var indexedTable = context.FindIndexedTable(table);
            if (indexedTable != null && indexedTable.IndexedColumns.Contains(column.LogicalName)) return "is in the Dataverse search index";
            if (table.CanEnableSyncToExternalSearchIndex == false) return null;

            var quickFind = table.QuickFind;
            if (quickFind == null || !quickFind.FindColumns.Concat(quickFind.ViewColumns).Contains(column.LogicalName, StringComparer.OrdinalIgnoreCase))
                return null;

            return indexedTable == null
                ? "is in the Quick Find view, so it will be indexed if Dataverse search is enabled for the table"
                : "is in the Quick Find view, which feeds the Dataverse search index";
        }
    }
}
