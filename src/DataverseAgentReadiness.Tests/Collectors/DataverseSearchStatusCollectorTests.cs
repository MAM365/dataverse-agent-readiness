using System;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Collectors.Dataverse;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;

namespace DataverseAgentReadiness.Tests.Collectors
{
    [TestClass]
    public class DataverseSearchStatusCollectorTests
    {
        private sealed class FakeWebApi : IWebApiClient
        {
            public Exception Error { get; set; }

            public string RequestedPath { get; private set; }

            public string Get(string relativePath)
            {
                RequestedPath = relativePath;
                if (Error != null) throw Error;
                return RealSamples.SearchStatusWebApiResponse;
            }
        }

        private static FakeOrganizationService CreateService(bool? isSearchEnabled)
        {
            var organization = new Entity("organization");
            if (isSearchEnabled.HasValue) organization["isexternalsearchindexenabled"] = isSearchEnabled.Value;
            return new FakeOrganizationService
            {
                OnQuery = query => new[] { organization },
                OnExecute = request => throw new InvalidOperationException("Expected non-empty Guid.")
            };
        }

        [TestMethod]
        public void GetSearchStatus_SearchDisabled_ReturnsNotProvisionedWithoutCallingTheWebApi()
        {
            var webApi = new FakeWebApi();

            var result = new DataverseSearchStatusCollector(CreateService(false), webApi).GetSearchStatus();

            Assert.AreEqual(SearchProvisioningStatus.NotProvisioned, result.Status);
            Assert.AreEqual(0, result.Tables.Count);
            Assert.IsNull(webApi.RequestedPath);
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(null)]
        public void GetSearchStatus_SearchEnabledOrSettingMissing_ReadsTheWebApi(bool? isSearchEnabled)
        {
            var webApi = new FakeWebApi();

            var result = new DataverseSearchStatusCollector(CreateService(isSearchEnabled), webApi).GetSearchStatus();

            Assert.AreEqual("searchstatus", webApi.RequestedPath);
            Assert.AreEqual(SearchProvisioningStatus.Provisioned, result.Status);
            Assert.AreEqual(26, result.Tables.Count);
        }

        [TestMethod]
        public void GetSearchStatus_WebApiFails_DoesNotHideTheError()
        {
            var webApi = new FakeWebApi { Error = new InvalidOperationException("Server error") };

            Assert.ThrowsExactly<InvalidOperationException>(() => new DataverseSearchStatusCollector(CreateService(true), webApi).GetSearchStatus());
        }

        [TestMethod]
        public void WebApiClient_WithoutConnectedClient_FailsWithAClearMessage()
        {
            var error = Assert.ThrowsExactly<InvalidOperationException>(() => new CrmServiceClientWebApi(null).Get("searchstatus"));

            StringAssert.Contains(error.Message, "Web API");
        }
    }
}
