using System;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Collectors
{
    [TestClass]
    public class SearchStatusParserTests
    {
        [TestMethod]
        public void Parse_ProvisionedLearnSample_ReturnsTablesAndIndexedColumns()
        {
            var result = SearchStatusParser.Parse(LearnSamples.SearchStatusProvisioned);

            Assert.AreEqual(SearchProvisioningStatus.Provisioned, result.Status);
            Assert.AreEqual("provisioned", result.RawStatus);
            Assert.AreEqual(2, result.Tables.Count);

            var account = result.Tables["Account"];
            Assert.AreEqual("EntitySyncComplete", account.EntityStatus);
            Assert.AreEqual(3, account.IndexedColumns.Count);
            Assert.IsTrue(account.IndexedColumns.Contains("emailaddress1"));
        }

        [TestMethod]
        public void ParseWebApiResponse_RealSample_ReturnsTablesAndIndexedColumns()
        {
            var result = SearchStatusParser.ParseWebApiResponse(RealSamples.SearchStatusWebApiResponse);

            Assert.AreEqual(SearchProvisioningStatus.Provisioned, result.Status);
            Assert.AreEqual(26, result.Tables.Count);
            Assert.AreEqual("EntitySyncComplete", result.Tables["account"].EntityStatus);
            Assert.AreEqual(16, result.Tables["account"].IndexedColumns.Count);
            Assert.IsTrue(result.Tables["account"].IndexedColumns.Contains("emailaddress1"));
        }

        [TestMethod]
        [DataRow(@"{""value"":{""status"":""provisioned""}}")]
        [DataRow(@"{""response"":{""value"":{""status"":""provisioned""}}}")]
        [DataRow("")]
        public void ParseWebApiResponse_WithoutResponseText_ThrowsFormatException(string body)
        {
            Assert.ThrowsExactly<FormatException>(() => SearchStatusParser.ParseWebApiResponse(body));
        }

        [TestMethod]
        public void Parse_NotProvisionedLearnSample_ReturnsNoTables()
        {
            var result = SearchStatusParser.Parse(LearnSamples.SearchStatusNotProvisioned);

            Assert.AreEqual(SearchProvisioningStatus.NotProvisioned, result.Status);
            Assert.AreEqual(0, result.Tables.Count);
        }

        [TestMethod]
        public void Parse_ProvisioningInProgress_IsRecognised()
        {
            Assert.AreEqual(SearchProvisioningStatus.ProvisioningInProgress,
                SearchStatusParser.Parse(@"{""value"":{""status"":""provisioninginprogress""}}").Status);
        }

        [TestMethod]
        public void Parse_UnknownStatus_KeepsRawValue()
        {
            var result = SearchStatusParser.Parse(@"{""value"":{""status"":""somethingnew""}}");

            Assert.AreEqual(SearchProvisioningStatus.Unknown, result.Status);
            Assert.AreEqual("somethingnew", result.RawStatus);
        }

        [TestMethod]
        public void Parse_InvalidJson_ThrowsFormatException()
        {
            Assert.ThrowsExactly<FormatException>(() => SearchStatusParser.Parse("{not json"));
        }

        [TestMethod]
        public void Parse_MissingValueWrapper_ThrowsFormatException()
        {
            Assert.ThrowsExactly<FormatException>(() => SearchStatusParser.Parse(@"{""status"":""provisioned""}"));
        }

        [TestMethod]
        public void Parse_Empty_ThrowsFormatException()
        {
            Assert.ThrowsExactly<FormatException>(() => SearchStatusParser.Parse(""));
        }
    }
}
