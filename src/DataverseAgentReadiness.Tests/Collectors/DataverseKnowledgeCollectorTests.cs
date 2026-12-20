using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Collectors.Dataverse;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace DataverseAgentReadiness.Tests.Collectors
{
    [TestClass]
    public class DataverseKnowledgeCollectorTests
    {
        private readonly Guid sourceId = Guid.NewGuid();
        private readonly Guid tableId = Guid.NewGuid();
        private readonly List<QueryExpression> queries = new List<QueryExpression>();

        [TestMethod]
        public void GetSources_ReturnsActiveSourcesWithTheirTablesAndAgents()
        {
            var unusedId = Guid.NewGuid();
            var sources = Create(query => Answer(query, unusedId)).GetSources();

            var source = sources.Single(s => s.Id == sourceId);
            Assert.AreEqual("Contracts", source.Name);
            Assert.AreEqual("Dataverse search", source.SearchType);
            Assert.AreEqual(tableId, source.Tables.Single().Id);
            Assert.AreEqual("mam_servicecontract", source.Tables.Single().TableLogicalName);
            Assert.AreEqual("Helper", source.Usages.Single().AgentName);
            Assert.AreEqual("All contracts", source.Usages.Single().Description);

            var unused = sources.Single(s => s.Id == unusedId);
            Assert.AreEqual("msft_system", unused.Name);
            Assert.AreEqual(0, unused.Usages.Count);
            Assert.AreEqual("account", unused.Tables.Single().TableLogicalName);
        }

        [TestMethod]
        public void GetSources_ReadsActiveRecordsAndKnowledgeComponentsOfAgents()
        {
            Create(query => Answer(query, Guid.NewGuid())).GetSources();

            Assert.IsTrue(queries.All(q => q.Criteria.Conditions.Any(c => c.AttributeName == "statecode" && 0.Equals(c.Values.Single()))));
            var components = queries.Single(q => q.EntityName == "botcomponent");
            Assert.AreEqual(16, components.Criteria.Conditions.Single(c => c.AttributeName == "componenttype").Values.Single());
            Assert.AreEqual(ConditionOperator.NotNull, components.Criteria.Conditions.Single(c => c.AttributeName == "parentbotid").Operator);
            Assert.AreEqual("botcomponent_dvtablesearch", components.LinkEntities.Single().LinkToEntityName);
        }

        [TestMethod]
        public void GetSources_WithoutSource_DoesNotReadTheTables()
        {
            Assert.AreEqual(0, Create(query => new Entity[0]).GetSources().Count);
            Assert.AreEqual(1, queries.Count);
        }

        [TestMethod]
        public void GetSynonymColumns_IgnoresRowsWithoutSynonyms()
        {
            var columns = Create(query => new[]
            {
                Synonyms("mam_annualamount", "yearly price"),
                Synonyms("mam_startdate", " "),
                new Entity("copilotsynonyms") { ["columnlogicalname"] = "mam_other", ["synonyms"] = "orphan" }
            }).GetSynonymColumns();

            Assert.AreEqual("mam_annualamount", columns.Single().Value.Single());
            Assert.AreEqual(tableId, columns.Single().Key);
        }

        [TestMethod]
        public void GetGlossaryTermCounts_CountsTermsPerSource()
        {
            var term = new Entity("copilotglossaryterm") { ["skill"] = new EntityReference("dvtablesearch", sourceId) };

            Assert.AreEqual(2, Create(query => new[] { term, term, new Entity("copilotglossaryterm") }).GetGlossaryTermCounts()[sourceId]);
        }

        private IEnumerable<Entity> Answer(QueryExpression query, Guid unusedId)
        {
            switch (query.EntityName)
            {
                case "dvtablesearch":
                    return new[]
                    {
                        new Entity("dvtablesearch", sourceId) { ["name"] = "Contracts_x1y2", ["searchtype"] = new OptionSetValue(0) },
                        new Entity("dvtablesearch", unusedId) { ["name"] = "msft_system", ["searchtype"] = new OptionSetValue(0) }
                    };
                case "dvtablesearchentity":
                    return new[]
                    {
                        new Entity("dvtablesearchentity", tableId) { ["entitylogicalname"] = "mam_servicecontract", ["dvtablesearch"] = new EntityReference("dvtablesearch", sourceId) },
                        new Entity("dvtablesearchentity", Guid.NewGuid()) { ["entitylogicalname"] = "account", ["dvtablesearch"] = new EntityReference("dvtablesearch", unusedId) },
                        new Entity("dvtablesearchentity", Guid.NewGuid())
                    };
                default:
                    return new[]
                    {
                        new Entity("botcomponent", Guid.NewGuid())
                        {
                            ["name"] = "Contracts",
                            ["description"] = "All contracts",
                            ["parentbotid"] = new EntityReference("bot", Guid.NewGuid()) { Name = "Helper" },
                            ["source.dvtablesearchid"] = new AliasedValue("botcomponent_dvtablesearch", "dvtablesearchid", sourceId)
                        }
                    };
            }
        }

        private Entity Synonyms(string column, string synonyms)
        {
            return new Entity("copilotsynonyms") { ["columnlogicalname"] = column, ["synonyms"] = synonyms, ["skillentity"] = new EntityReference("dvtablesearchentity", tableId) };
        }

        private DataverseKnowledgeCollector Create(Func<QueryExpression, IEnumerable<Entity>> answer)
        {
            return new DataverseKnowledgeCollector(new FakeOrganizationService
            {
                OnQuery = query =>
                {
                    queries.Add(query);
                    return answer(query);
                }
            });
        }
    }
}
