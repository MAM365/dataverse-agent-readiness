using System;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>Data shared by all rules of one evaluation.</summary>
    public sealed class RuleContext
    {
        /// <summary>Creates the context.</summary>
        public RuleContext(RuleSettings settings, SearchStatusInfo searchStatus)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            SearchStatus = searchStatus;
        }

        /// <summary>Thresholds and word lists.</summary>
        public RuleSettings Settings { get; }

        /// <summary>Dataverse search status; null when it could not be read.</summary>
        public SearchStatusInfo SearchStatus { get; }

        /// <summary>Returns the search index entry of a table, or null when it is not indexed or the status is unknown.</summary>
        public SearchTableStatus FindIndexedTable(TableInfo table)
        {
            SearchTableStatus indexed = null;
            SearchStatus?.Tables.TryGetValue(table.LogicalName, out indexed);
            return indexed;
        }
    }
}
