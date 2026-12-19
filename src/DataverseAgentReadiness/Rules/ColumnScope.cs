using System;
using System.Collections.Generic;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>Decides which columns the rules look at.</summary>
    public static class ColumnScope
    {
        private static readonly HashSet<string> AuditColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "createdby", "createdon", "createdonbehalfby", "modifiedby", "modifiedon", "modifiedonbehalfby", "overriddencreatedon",
            "importsequencenumber", "timezoneruleversionnumber", "utcconversiontimezonecode", "versionnumber"
        };

        /// <summary>True when the column can be read, is not a helper column and is not the primary key.</summary>
        public static bool IsReadable(ColumnInfo column)
        {
            return column.IsValidForRead && column.AttributeOf == null && !column.IsPrimaryId;
        }

        /// <summary>True when the description and naming rules (C01 to C05) apply to the column.</summary>
        public static bool IsInScope(ColumnInfo column, RuleSettings settings)
        {
            return IsReadable(column)
                && (column.Origin != ComponentOrigin.Microsoft || settings.IncludeSystemColumns)
                && !AuditColumns.Contains(column.LogicalName)
                && !IsBaseCurrencyColumn(column);
        }

        private static bool IsBaseCurrencyColumn(ColumnInfo column)
        {
            return column.Kind == ColumnKind.Money && column.LogicalName.EndsWith("_base", StringComparison.OrdinalIgnoreCase);
        }
    }
}
