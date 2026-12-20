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
        public void GetSources_ReturnsActiveSourcesWithTheirTables()
        {
            var source = Create(query => query.EntityName == "dvtablesearch"
                ? new[] { new Entity("dvtablesearch", sourceId) { ["name"] = "Contracts", ["description"] = "All contracts", ["searchtype"] = new OptionSetValue(0) } }
                : new[]
                {
                    new Entity("dvtablesearchentity", tableId) { ["entitylogicalname"] = "mam_servicecontract", ["dvtablesearch"] = new EntityReference("dvtablesearch", sourceId) },
                    new Entity("dvtablesearchentity", Guid.NewGuid()) { ["entitylogicalname"] = "account", ["dvtablesearch"] = new EntityReference("dvtablesearch", Guid.NewGuid()) },
                    new Entity("dvtablesearchentity", Guid.NewGuid())
                }).GetSources().Single();

            Assert.AreEqual("Contracts", source.Name);
            Assert.AreEqual("All contracts", source.Description);
            Assert.AreEqual("Dataverse search", source.SearchType);
            Assert.AreEqual(tableId, source.Tables.Single().Id);
            Assert.AreEqual("mam_servicecontract", source.Tables.Single().TableLogicalName);
            foreach (var query in queries)
            {
                var condition = query.Criteria.Conditions.Single();
                Assert.AreEqual("statecode", condition.AttributeName);
                Assert.AreEqual(0, condition.Values.Single());
            }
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
