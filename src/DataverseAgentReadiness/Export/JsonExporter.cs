using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Ui;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DataverseAgentReadiness.Export
{
    /// <summary>
    /// Writes the full scan result. The names are written here, not taken from the model classes, so renaming a class or a
    /// property does not change the format. Change <see cref="SchemaVersion"/> when the format changes. Pure.
    /// </summary>
    public static class JsonExporter
    {
        /// <summary>Version of the format.</summary>
        public const string SchemaVersion = "1.0";

        /// <summary>Returns the JSON text.</summary>
        /// <param name="scan">Scan with findings and scores.</param>
        /// <param name="toolVersion">Version of the tool.</param>
        public static string Export(ScanResult scan, string toolVersion)
        {
            return new JObject
            {
                ["schemaVersion"] = SchemaVersion,
                ["toolVersion"] = toolVersion,
                ["environment"] = new JObject
                {
                    ["name"] = scan.Environment?.OrganizationName,
                    ["url"] = scan.Environment?.Url,
                    ["baseLanguageCode"] = scan.Environment?.BaseLanguageCode
                },
                ["scan"] = new JObject
                {
                    ["startedOnUtc"] = scan.StartedOnUtc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                    ["durationSeconds"] = Round(scan.Duration.TotalSeconds),
                    ["isPartial"] = scan.WasCancelled,
                    ["requestedTableCount"] = scan.RequestedTableCount,
                    ["scannedTableCount"] = scan.Tables.Count,
                    ["missingTableCount"] = scan.MissingTableCount
                },
                ["score"] = new JObject
                {
                    ["value"] = scan.Score?.Value,
                    ["band"] = ScoreFormatter.FormatBand(scan.Score?.Band ?? ScoreBand.NotScored),
                    ["scoredTableCount"] = scan.Score?.ScoredTableCount
                },
                ["sensitiveColumns"] = new JObject
                {
                    ["total"] = scan.Score?.SensitiveColumnCount,
                    ["exposedToSearch"] = scan.Score?.ExposedSensitiveColumnCount,
                    ["onNonIndexedTables"] = scan.Score?.NonIndexedSensitiveColumnCount
                },
                ["search"] = scan.SearchStatus == null ? null : new JObject
                {
                    ["status"] = scan.SearchStatus.Status.ToString(),
                    ["indexedTableCount"] = scan.SearchStatus.Tables.Count
                },
                ["settings"] = CreateSettings(scan.Settings),
                ["findings"] = new JArray(ReportFindings.Get(scan).Select(CreateFinding)),
                ["notEvaluated"] = new JArray(scan.Issues.Select(i => new JObject
                {
                    ["scope"] = i.Scope,
                    ["ruleId"] = i.RuleId,
                    ["table"] = i.TableLogicalName,
                    ["column"] = i.ColumnLogicalName,
                    ["reason"] = i.Message
                })),
                ["knowledge"] = CreateKnowledge(scan.Knowledge),
                ["tables"] = new JArray(scan.Tables.OrderBy(t => t.LogicalName).Select(t => CreateTable(t, scan.SearchStatus)))
            }.ToString(Formatting.Indented);
        }

        private static JObject CreateFinding(ReportFinding row)
        {
            return new JObject
            {
                ["ruleId"] = row.Finding.RuleId,
                ["severity"] = row.Finding.Severity.ToString(),
                ["table"] = row.Finding.TableLogicalName,
                ["column"] = row.Finding.ColumnLogicalName,
                ["knowledgeSourceId"] = row.Finding.KnowledgeSourceId,
                ["object"] = row.Object,
                ["message"] = row.Finding.Message,
                ["remediation"] = row.Finding.Remediation,
                ["fixability"] = row.Finding.Fixability.ToString()
            };
        }

        private static JObject CreateSettings(RuleSettings settings)
        {
            return settings == null ? null : new JObject
            {
                ["includeSystemColumns"] = settings.IncludeSystemColumns,
                ["minimumTableDescriptionLength"] = settings.MinimumTableDescriptionLength,
                ["minimumColumnDescriptionLength"] = settings.MinimumColumnDescriptionLength,
                ["minimumKnowledgeDescriptionLength"] = settings.MinimumKnowledgeDescriptionLength,
                ["generatedKnowledgeDescriptions"] = CreateList(settings.GeneratedKnowledgeDescriptions),
                ["microsoftPrefixes"] = CreateList(settings.MicrosoftPrefixes),
                ["alwaysIncludedMicrosoftTables"] = CreateList(settings.AlwaysIncludedMicrosoftTables),
                ["placeholderNames"] = CreateList(settings.PlaceholderNames),
                ["codeWords"] = CreateList(settings.CodeWords),
                ["sensitiveWords"] = CreateList(settings.SensitiveWords)
            };
        }

        private static JObject CreateKnowledge(KnowledgeInfo knowledge)
        {
            return knowledge == null ? null : new JObject
            {
                ["sources"] = new JArray(knowledge.Sources.Select(s => CreateSource(s, knowledge))),
                ["ignoredSources"] = new JArray(knowledge.IgnoredSources.Select(s => CreateSource(s, knowledge)))
            };
        }

        private static JObject CreateSource(KnowledgeSource source, KnowledgeInfo knowledge)
        {
            var termCount = 0;
            knowledge.GlossaryTermCounts?.TryGetValue(source.Id, out termCount);
            return new JObject
            {
                ["id"] = source.Id,
                ["name"] = source.Name,
                ["searchType"] = source.SearchType,
                ["agents"] = new JArray(source.Usages.Select(u => new JObject { ["agent"] = u.AgentName, ["name"] = u.Name, ["description"] = u.Description })),
                ["glossaryTermCount"] = knowledge.GlossaryTermCounts == null ? (int?)null : termCount,
                ["tables"] = new JArray(source.Tables.Select(t => new JObject
                {
                    ["table"] = t.TableLogicalName,
                    ["columnsWithSynonyms"] = knowledge.SynonymColumns == null
                        ? null
                        : CreateList(knowledge.SynonymColumns.TryGetValue(t.Id, out var columns) ? columns : Enumerable.Empty<string>())
                }))
            };
        }

        private static JObject CreateTable(TableInfo table, SearchStatusInfo search)
        {
            SearchTableStatus indexed = null;
            search?.Tables.TryGetValue(table.LogicalName, out indexed);
            return new JObject
            {
                ["logicalName"] = table.LogicalName,
                ["schemaName"] = table.SchemaName,
                ["displayName"] = table.DisplayName.Text,
                ["description"] = table.Description.Text,
                ["origin"] = table.Origin.ToString(),
                ["isCustom"] = table.IsCustom,
                ["isManaged"] = table.IsManaged,
                ["changeTrackingEnabled"] = table.ChangeTrackingEnabled,
                ["canBeIndexed"] = table.CanEnableSyncToExternalSearchIndex,
                ["isIndexed"] = search == null ? (bool?)null : indexed != null,
                ["indexedColumns"] = indexed == null ? null : CreateList(indexed.IndexedColumns),
                ["score"] = CreateScore(table.Score),
                ["quickFind"] = CreateQuickFind(table.QuickFind),
                ["columns"] = new JArray(table.Columns.OrderBy(c => c.LogicalName).Select(CreateColumn))
            };
        }

        private static JObject CreateScore(TableScore score)
        {
            return score == null ? null : new JObject
            {
                ["value"] = score.Value,
                ["band"] = ScoreFormatter.FormatBand(score.Band),
                ["cap"] = score.Cap == ScoreCap.None ? null : score.Cap.ToString(),
                ["inScopeColumnCount"] = score.InScopeColumnCount,
                ["sensitiveColumnCount"] = score.SensitiveColumnCount,
                ["columnDescriptions"] = Round(score.DescriptionCoverage),
                ["tableDescription"] = Round(score.TableDescription),
                ["naming"] = Round(score.Naming),
                ["searchReadiness"] = Round(score.SearchReadiness),
                ["knowledge"] = Round(score.Knowledge)
            };
        }

        private static JObject CreateQuickFind(QuickFindInfo quickFind)
        {
            return quickFind == null || !quickFind.Exists ? null : new JObject
            {
                ["viewName"] = quickFind.ViewName,
                ["findColumns"] = CreateList(quickFind.FindColumns),
                ["viewColumns"] = CreateList(quickFind.ViewColumns),
                ["relatedFindColumns"] = CreateList(quickFind.RelatedFindColumns),
                ["relatedViewColumns"] = CreateList(quickFind.RelatedViewColumns),
                ["error"] = quickFind.Error
            };
        }

        private static JObject CreateColumn(ColumnInfo column)
        {
            return new JObject
            {
                ["logicalName"] = column.LogicalName,
                ["schemaName"] = column.SchemaName,
                ["displayName"] = column.DisplayName.Text,
                ["description"] = column.Description.Text,
                ["type"] = column.Kind.ToString(),
                ["origin"] = column.Origin.ToString(),
                ["isCustom"] = column.IsCustom,
                ["isSecured"] = column.IsSecured,
                ["isPrimaryName"] = column.IsPrimaryName
            };
        }

        private static JArray CreateList(IEnumerable<string> values) => new JArray(values.Cast<object>().ToArray());

        private static double? Round(double? value) => value.HasValue ? Math.Round(value.Value, 1) : (double?)null;
    }
}
