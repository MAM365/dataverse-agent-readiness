using System;
using System.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>Decides which tables a table rule looks at.</summary>
    public static class TableScope
    {
        /// <summary>
        /// True when the rule applies to the table: always for customer and managed tables; for Microsoft tables, only when the rule
        /// supports them and the table is user-facing or in <see cref="RuleSettings.AlwaysIncludedMicrosoftTables"/>.
        /// </summary>
        public static bool IsInScope(TableInfo table, ITableRule rule, RuleSettings settings)
        {
            if (table.Origin != ComponentOrigin.Microsoft) return true;

            return rule.AppliesToMicrosoftTables
                && (IsUserFacing(table) || settings.AlwaysIncludedMicrosoftTables.Contains(table.LogicalName, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>
        /// True for the Microsoft tables business users work with, such as account or task. No single property tells this, so several are combined:
        /// https://learn.microsoft.com/power-apps/developer/data-platform/webapi/reference/entitymetadata
        /// </summary>
        private static bool IsUserFacing(TableInfo table)
        {
            return !table.IsCustom
                && table.IsValidForAdvancedFind
                && table.IsCustomizable
                && table.CanEnableSyncToExternalSearchIndex == true
                && table.IsUserOwned
                && !table.IsIntersect;
        }
    }
}
