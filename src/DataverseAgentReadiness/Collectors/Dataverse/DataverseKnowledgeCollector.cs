using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace DataverseAgentReadiness.Collectors.Dataverse
{
    /// <summary>
    /// Reads the active records of <c>dvtablesearch</c>, <c>botcomponent</c>, <c>dvtablesearchentity</c>, <c>copilotsynonyms</c> and <c>copilotglossaryterm</c>.
    /// Columns: https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/dvtablesearch and
    /// https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/botcomponent and
    /// https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/dvtablesearchentity and
    /// https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/copilotsynonyms and
    /// https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/copilotglossaryterm
    /// </summary>
    public sealed class DataverseKnowledgeCollector : IKnowledgeCollector
    {
        private const int ActiveState = 0;
        private const int KnowledgeSourceComponentType = 16;
        private const string SourceIdAlias = "source.dvtablesearchid";

        private readonly IOrganizationService service;

        /// <summary>Creates the collector.</summary>
        public DataverseKnowledgeCollector(IOrganizationService service)
        {
            this.service = service ?? throw new ArgumentNullException(nameof(service));
        }

        /// <inheritdoc />
        public IList<KnowledgeSource> GetSources()
        {
            var sources = RetrieveActive("dvtablesearch", "name", "searchtype")
                .Select(e => new KnowledgeSource
                {
                    Id = e.Id,
                    Name = e.GetAttributeValue<string>("name"),
                    SearchType = FormatSearchType(e.GetAttributeValue<OptionSetValue>("searchtype")?.Value)
                })
                .ToList();
            if (sources.Count == 0) return sources;

            var tables = RetrieveActive("dvtablesearchentity", "entitylogicalname", "dvtablesearch")
                .ToLookup(
                    e => e.GetAttributeValue<EntityReference>("dvtablesearch")?.Id,
                    e => new KnowledgeTable { Id = e.Id, TableLogicalName = e.GetAttributeValue<string>("entitylogicalname") });
            var usages = GetUsages();
            foreach (var source in sources)
            {
                source.Tables = tables[source.Id].ToList();
                source.Usages = usages[source.Id].ToList();
                if (source.Usages.Count > 0) source.Name = string.Join(", ", source.Usages.Select(u => u.Name).Distinct());
            }

            return sources;
        }

        /// <inheritdoc />
        public IDictionary<Guid, ISet<string>> GetSynonymColumns()
        {
            return RetrieveActive("copilotsynonyms", "columnlogicalname", "synonyms", "skillentity")
                .Where(e => e.GetAttributeValue<EntityReference>("skillentity") != null
                    && !string.IsNullOrEmpty(e.GetAttributeValue<string>("columnlogicalname"))
                    && !string.IsNullOrWhiteSpace(e.GetAttributeValue<string>("synonyms")))
                .GroupBy(e => e.GetAttributeValue<EntityReference>("skillentity").Id, e => e.GetAttributeValue<string>("columnlogicalname"))
                .ToDictionary(g => g.Key, g => (ISet<string>)new HashSet<string>(g, StringComparer.OrdinalIgnoreCase));
        }

        /// <inheritdoc />
        public IDictionary<Guid, int> GetGlossaryTermCounts()
        {
            return RetrieveActive("copilotglossaryterm", "skill")
                .Where(e => e.GetAttributeValue<EntityReference>("skill") != null)
                .GroupBy(e => e.GetAttributeValue<EntityReference>("skill").Id)
                .ToDictionary(g => g.Key, g => g.Count());
        }

        /// <summary>The description typed in Copilot Studio is on the component of the agent; the one of <c>dvtablesearch</c> stays empty.</summary>
        private ILookup<Guid, KnowledgeUsage> GetUsages()
        {
            var query = CreateActiveQuery("botcomponent", "name", "description", "parentbotid");
            query.Criteria.AddCondition("componenttype", ConditionOperator.Equal, KnowledgeSourceComponentType);
            query.Criteria.AddCondition("parentbotid", ConditionOperator.NotNull);
            var link = query.AddLink("botcomponent_dvtablesearch", "botcomponentid", "botcomponentid");
            link.EntityAlias = "source";
            link.Columns = new ColumnSet("dvtablesearchid");

            return QueryPager.RetrieveAll(service, query)
                .Where(e => e.Contains(SourceIdAlias))
                .ToLookup(
                    e => (Guid)e.GetAttributeValue<AliasedValue>(SourceIdAlias).Value,
                    e => new KnowledgeUsage
                    {
                        Name = e.GetAttributeValue<string>("name"),
                        AgentName = e.GetAttributeValue<EntityReference>("parentbotid")?.Name,
                        Description = e.GetAttributeValue<string>("description")
                    });
        }

        private IEnumerable<Entity> RetrieveActive(string tableName, params string[] columns)
        {
            return QueryPager.RetrieveAll(service, CreateActiveQuery(tableName, columns));
        }

        private static QueryExpression CreateActiveQuery(string tableName, params string[] columns)
        {
            var query = new QueryExpression(tableName) { ColumnSet = new ColumnSet(columns) };
            query.Criteria.AddCondition("statecode", ConditionOperator.Equal, ActiveState);
            return query;
        }

        private static string FormatSearchType(int? value)
        {
            switch (value)
            {
                case 0: return "Dataverse search";
                case 1: return "federated search";
                default: return "unknown search type";
            }
        }
    }
}
