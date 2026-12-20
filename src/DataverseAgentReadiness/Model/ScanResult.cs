using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Rules;

namespace DataverseAgentReadiness.Model
{
    /// <summary>Everything collected by one scan, with the findings of the rules.</summary>
    public sealed class ScanResult
    {
        /// <summary>Organization information.</summary>
        public EnvironmentInfo Environment { get; set; }

        /// <summary>Dataverse search status; null when it could not be read (see <see cref="Issues"/>).</summary>
        public SearchStatusInfo SearchStatus { get; set; }

        /// <summary>Publishers of the environment; null when they could not be read.</summary>
        public IList<PublisherInfo> Publishers { get; set; }

        /// <summary>Dataverse knowledge sources of the agents; null when they could not be read.</summary>
        public KnowledgeInfo Knowledge { get; set; }

        /// <summary>Findings of the rules; filled by the rule engine.</summary>
        public IList<Finding> Findings { get; set; } = new List<Finding>();

        /// <summary>Settings the rules were run with; filled by the rule engine.</summary>
        public RuleSettings Settings { get; set; }

        /// <summary>Score of the scan; null until the score calculator has run.</summary>
        public EnvironmentScore Score { get; set; }

        /// <summary>Collected tables.</summary>
        public IList<TableInfo> Tables { get; set; } = new List<TableInfo>();

        /// <summary>Number of table components of the solutions that match no table of the environment; they are not scanned.</summary>
        public int MissingTableCount { get; set; }

        /// <summary>Number of existing tables requested; higher than <see cref="Tables"/> when the scan was cancelled or a table failed.</summary>
        public int RequestedTableCount { get; set; }

        /// <summary>Items that could not be collected; the scan continues past them.</summary>
        public IList<CollectionIssue> Issues { get; set; } = new List<CollectionIssue>();

        /// <summary>True when the user cancelled before all tables were collected.</summary>
        public bool WasCancelled { get; set; }

        /// <summary>UTC start time.</summary>
        public DateTime StartedOnUtc { get; set; }

        /// <summary>Collection duration.</summary>
        public TimeSpan Duration { get; set; }

        /// <summary>Returns the findings of a table, including those of the knowledge sources that use it.</summary>
        public IEnumerable<Finding> GetFindings(TableInfo table)
        {
            var sourceIds = Knowledge == null ? new HashSet<Guid>() : new HashSet<Guid>(Knowledge.GetSources(table.LogicalName).Select(s => s.Id));
            return Findings.Where(f => f.KnowledgeSourceId.HasValue ? sourceIds.Contains(f.KnowledgeSourceId.Value) : f.TableLogicalName == table.LogicalName);
        }
    }

    /// <summary>Something that could not be collected, with the reason ("Not evaluated").</summary>
    public sealed class CollectionIssue
    {
        /// <summary>What failed, e.g. a table logical name or "searchstatus".</summary>
        public string Scope { get; set; }

        /// <summary>Rule that failed on one table or column; null for any other issue.</summary>
        public string RuleId { get; set; }

        /// <summary>Table the rule failed on; null when <see cref="RuleId"/> is null.</summary>
        public string TableLogicalName { get; set; }

        /// <summary>Column the rule failed on; null for a table rule.</summary>
        public string ColumnLogicalName { get; set; }

        /// <summary>Knowledge source the rule failed on; null for any other rule.</summary>
        public Guid? KnowledgeSourceId { get; set; }

        /// <summary>Error message.</summary>
        public string Message { get; set; }
    }
}
