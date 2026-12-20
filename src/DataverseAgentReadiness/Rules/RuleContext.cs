using System;
using System.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>Data shared by all rules of one evaluation.</summary>
    public sealed class RuleContext
    {
        /// <summary>Creates the context.</summary>
        public RuleContext(RuleSettings settings, SearchStatusInfo searchStatus, KnowledgeInfo knowledge = null)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            SearchStatus = searchStatus;
            Knowledge = knowledge;
        }

        /// <summary>Thresholds and word lists.</summary>
        public RuleSettings Settings { get; }

        /// <summary>Dataverse search status; null when it could not be read.</summary>
        public SearchStatusInfo SearchStatus { get; }

        /// <summary>Dataverse knowledge sources of the agents; null when they could not be read.</summary>
        public KnowledgeInfo Knowledge { get; }

        /// <summary>True when an agent uses the table as knowledge.</summary>
        public bool IsUsedAsKnowledge(TableInfo table) => Knowledge != null && Knowledge.GetSources(table.LogicalName).Any();

        /// <summary>Returns why the knowledge rules cannot run, or null when the knowledge sources were read.</summary>
        public string GetKnowledgeNotReadReason() => Knowledge == null ? "The knowledge sources could not be read." : null;

        /// <summary>Returns the search index entry of a table, or null when it is not indexed or the status is unknown.</summary>
        public SearchTableStatus FindIndexedTable(TableInfo table)
        {
            SearchTableStatus indexed = null;
            SearchStatus?.Tables.TryGetValue(table.LogicalName, out indexed);
            return indexed;
        }
    }
}
