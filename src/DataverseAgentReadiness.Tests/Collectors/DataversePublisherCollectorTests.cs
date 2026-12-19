using System.Linq;
using DataverseAgentReadiness.Collectors.Dataverse;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;

namespace DataverseAgentReadiness.Tests.Collectors
{
    [TestClass]
    public class DataversePublisherCollectorTests
    {
        [TestMethod]
        public void GetPublishers_MapsColumnsAndAcceptsMissingPrefix()
        {
            var service = new FakeOrganizationService
            {
                OnQuery = query =>
                {
                    Assert.AreEqual("publisher", query.EntityName);
                    return new[]
                    {
                        new Entity("publisher") { ["uniquename"] = "MAMLAB", ["friendlyname"] = "MAM Lab", ["customizationprefix"] = "mam" },
                        new Entity("publisher") { ["uniquename"] = "MicrosoftCorporation" }
                    };
                }
            };

            var publishers = new DataversePublisherCollector(service).GetPublishers();

            Assert.AreEqual("MAMLAB|MAM Lab|mam", string.Join("|", publishers.First().UniqueName, publishers.First().FriendlyName, publishers.First().Prefix));
            Assert.IsNull(publishers.Last().Prefix);
        }
    }
}
