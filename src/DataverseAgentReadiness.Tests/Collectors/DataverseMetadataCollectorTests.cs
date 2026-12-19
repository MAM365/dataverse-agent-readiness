using System;
using System.Linq;
using DataverseAgentReadiness.Collectors.Dataverse;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;

namespace DataverseAgentReadiness.Tests.Collectors
{
    [TestClass]
    public class DataverseMetadataCollectorTests
    {
        [TestMethod]
        public void GetAllTableIds_ReadsTablesOnlyIncludingUnpublishedOnes()
        {
            var id = Guid.NewGuid();
            RetrieveAllEntitiesRequest sent = null;
            var service = new FakeOrganizationService
            {
                OnExecute = request =>
                {
                    sent = (RetrieveAllEntitiesRequest)request;
                    return new RetrieveAllEntitiesResponse { Results = { ["EntityMetadata"] = new[] { new EntityMetadata { MetadataId = id } } } };
                }
            };

            var result = new DataverseMetadataCollector(service).GetAllTableIds();

            Assert.AreEqual(id, result.Single());
            Assert.AreEqual(EntityFilters.Entity, sent.EntityFilters);
            Assert.IsTrue(sent.RetrieveAsIfPublished);
        }
    }
}
