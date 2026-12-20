using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Collectors.Dataverse;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;

namespace DataverseAgentReadiness.Tests.Collectors
{
    [TestClass]
    public class ScopeLoaderTests
    {
        private readonly Guid solutionId = Guid.NewGuid();
        private readonly Guid emptySolutionId = Guid.NewGuid();
        private readonly Guid tableId = Guid.NewGuid();

        [TestMethod]
        public void Load_ReturnsSolutionsWithTheirTables()
        {
            var scope = Load(query => new Entity[0]);

            Assert.AreEqual(2, scope.Solutions.Count);
            Assert.AreEqual(tableId, scope.TableIdsBySolution[solutionId].Single());
            Assert.IsFalse(scope.TableIdsBySolution.ContainsKey(emptySolutionId));
            Assert.AreEqual("account", scope.Tables.Single().LogicalName);
            Assert.AreEqual(ComponentOrigin.Microsoft, scope.Tables.Single().Origin);
        }

        [TestMethod]
        public void Load_UnreadablePublishers_DoNotBlockTheScope()
        {
            Assert.AreEqual(1, Load(query => throw new InvalidOperationException("denied")).Tables.Count);
        }

        private ScopeData Load(Func<QueryExpression, IEnumerable<Entity>> readPublishers)
        {
            var service = new FakeOrganizationService
            {
                OnQuery = query =>
                {
                    switch (query.EntityName)
                    {
                        case "solution": return new[] { new Entity("solution", solutionId), new Entity("solution", emptySolutionId) };
                        case "solutioncomponent": return new[] { new Entity("solutioncomponent") { ["objectid"] = tableId, ["solutionid"] = new EntityReference("solution", solutionId) } };
                        case "organization": return new[] { new Entity("organization") { ["languagecode"] = 1033 } };
                        default: return readPublishers(query);
                    }
                },
                OnExecute = request => new RetrieveAllEntitiesResponse
                {
                    Results = { ["EntityMetadata"] = new[] { new EntityMetadata { MetadataId = tableId, LogicalName = "account" } } }
                }
            };

            return new ScopeLoader(new DataverseSolutionCollector(service), new DataverseMetadataCollector(service), new DataversePublisherCollector(service), new RuleSettings()).Load();
        }
    }
}
