using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Collectors
{
    /// <summary>
    /// Runs the collectors for a set of tables. A failure on one item is recorded as a <see cref="CollectionIssue"/>
    /// and the scan continues. Solution components that match no existing table are only counted. Has no Dataverse or UI dependency, so it is tested with fakes.
    /// </summary>
    public sealed class ScanCollector
    {
        private readonly IMetadataCollector metadata;
        private readonly IQuickFindCollector quickFind;
        private readonly ISearchStatusCollector searchStatus;
        private readonly IPublisherCollector publishers;
        private readonly IKnowledgeCollector knowledge;

        /// <summary>Creates the collector.</summary>
        public ScanCollector(
            IMetadataCollector metadata,
            IQuickFindCollector quickFind,
            ISearchStatusCollector searchStatus,
            IPublisherCollector publishers,
            IKnowledgeCollector knowledge)
        {
            this.metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
            this.quickFind = quickFind ?? throw new ArgumentNullException(nameof(quickFind));
            this.searchStatus = searchStatus ?? throw new ArgumentNullException(nameof(searchStatus));
            this.publishers = publishers ?? throw new ArgumentNullException(nameof(publishers));
            this.knowledge = knowledge ?? throw new ArgumentNullException(nameof(knowledge));
        }

        /// <summary>Collects the environment, the search status, the publishers, the knowledge sources and every requested table.</summary>
        /// <param name="tableIds">Metadata ids of the tables to collect.</param>
        /// <param name="reportProgress">Called before each table with (percent, message); may be null.</param>
        /// <param name="isCancellationRequested">Polled before each table; may be null.</param>
        public ScanResult Collect(IEnumerable<Guid> tableIds, Action<int, string> reportProgress, Func<bool> isCancellationRequested)
        {
            var ids = (tableIds ?? throw new ArgumentNullException(nameof(tableIds))).Distinct().ToList();
            var stopwatch = Stopwatch.StartNew();
            var result = new ScanResult { StartedOnUtc = DateTime.UtcNow, RequestedTableCount = ids.Count };

            result.Environment = metadata.GetEnvironment();
            result.Environment.LanguageCodes = Try(result, "Languages", () => metadata.GetLanguageCodes());
            result.SearchStatus = Try(result, DataverseConstants.SearchStatusMessage, () => searchStatus.GetSearchStatus());
            result.Publishers = Try(result, "Publishers", () => publishers.GetPublishers());
            result.Knowledge = CollectKnowledge(result);

            CollectTables(result, ids, reportProgress, isCancellationRequested);

            result.Duration = stopwatch.Elapsed;
            return result;
        }

        private KnowledgeInfo CollectKnowledge(ScanResult result)
        {
            var sources = Try(result, "Knowledge sources", () => knowledge.GetSources());
            if (sources == null) return null;

            var info = new KnowledgeInfo
            {
                Sources = sources.Where(s => s.Usages.Count > 0).ToList(),
                IgnoredSources = sources.Where(s => s.Usages.Count == 0).ToList()
            };
            if (info.Sources.Count == 0) return info;

            info.SynonymColumns = Try(result, "Synonyms", () => knowledge.GetSynonymColumns());
            info.GlossaryTermCounts = Try(result, "Glossary terms", () => knowledge.GetGlossaryTermCounts());
            return info;
        }

        private void CollectTables(ScanResult result, List<Guid> ids, Action<int, string> reportProgress, Func<bool> isCancellationRequested)
        {
            var missingTablesRemoved = false;
            var index = 0;

            while (index < ids.Count)
            {
                if (isCancellationRequested != null && isCancellationRequested())
                {
                    result.WasCancelled = true;
                    return;
                }

                reportProgress?.Invoke(index * 100 / ids.Count, "Collecting table " + (index + 1) + " of " + ids.Count + "...");

                var id = ids[index];
                try
                {
                    var table = metadata.GetTable(id, result.Environment.BaseLanguageCode);
                    table.QuickFind = Try(result, table.LogicalName + " (Quick Find view)", () => quickFind.GetQuickFind(table.LogicalName));
                    if (table.QuickFind?.Error != null)
                        result.Issues.Add(new CollectionIssue { Scope = table.LogicalName + " (Quick Find view)", Message = table.QuickFind.Error });
                    result.Tables.Add(table);
                }
                catch (Exception ex)
                {
                    // The list of all tables is read only after a first failure, so ordinary scans do not pay for it.
                    if (!missingTablesRemoved)
                    {
                        missingTablesRemoved = true;
                        RemoveMissingTables(result, ids, index);
                        if (index >= ids.Count || ids[index] != id) continue;
                    }

                    AddIssue(result, id.ToString(), ex);
                }

                index++;
            }
        }

        /// <summary>Removes, from the given index, the ids that match no table of the environment.</summary>
        private void RemoveMissingTables(ScanResult result, List<Guid> ids, int startIndex)
        {
            var existingIds = Try(result, "List of all tables", () => metadata.GetAllTableIds());
            if (existingIds == null) return;

            var remaining = ids.Skip(startIndex).Where(existingIds.Contains).ToList();
            result.MissingTableCount = ids.Count - startIndex - remaining.Count;
            ids.RemoveRange(startIndex, ids.Count - startIndex);
            ids.AddRange(remaining);
            result.RequestedTableCount = ids.Count;
        }

        private static void AddIssue(ScanResult result, string scope, Exception error)
        {
            result.Issues.Add(new CollectionIssue { Scope = scope, Message = error.Message });
        }

        private static T Try<T>(ScanResult result, string scope, Func<T> action) where T : class
        {
            try
            {
                return action();
            }
            catch (Exception ex)
            {
                AddIssue(result, scope, ex);
                return null;
            }
        }
    }
}
