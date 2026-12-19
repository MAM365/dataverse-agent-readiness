using System.Linq;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Collectors
{
    [TestClass]
    public class QuickFindViewParserTests
    {
        [TestMethod]
        public void Parse_LearnSample_ReturnsQuickFindConditionsOnly()
        {
            var result = QuickFindViewParser.Parse("Quick Find Active Accounts", LearnSamples.AccountQuickFindFetchXml, null);

            Assert.IsNull(result.Error);
            Assert.IsTrue(result.Exists);
            CollectionAssert.AreEqual(
                new[] { "telephone2", "telephone1", "emailaddress1", "accountnumber", "name" },
                result.FindColumns.ToArray());
            Assert.IsFalse(result.FindColumns.Contains("statecode"));
        }

        [TestMethod]
        public void Parse_LayoutXmlLearnSample_SplitsMainAndRelatedViewColumns()
        {
            var result = QuickFindViewParser.Parse("v", LearnSamples.AccountQuickFindFetchXml, LearnSamples.OpportunityLayoutXml);

            CollectionAssert.AreEqual(
                new[] { "name", "customerid", "estimatedclosedate", "estimatedvalue", "closeprobability", "opportunityratingcode" },
                result.ViewColumns.ToArray());
            CollectionAssert.AreEqual(new[] { "opportunitycustomeridcontactcontactid.emailaddress1" }, result.RelatedViewColumns.ToArray());
        }

        [TestMethod]
        public void Parse_ConditionInsideLinkEntity_IsRelatedFindColumn()
        {
            const string fetch = @"<fetch><entity name='cr123_project'>
  <link-entity name='account' from='accountid' to='cr123_accountid' alias='acc'>
    <filter type='or' isquickfindfields='1'>
      <condition attribute='name' operator='like' value='{0}' />
    </filter>
  </link-entity>
  <filter type='or' isquickfindfields='1'>
    <condition attribute='cr123_name' operator='like' value='{0}' />
    <condition attribute='cr123_code' operator='like' value='{0}' />
  </filter>
</entity></fetch>";

            var result = QuickFindViewParser.Parse("v", fetch, null);

            CollectionAssert.AreEqual(new[] { "cr123_name", "cr123_code" }, result.FindColumns.ToArray());
            CollectionAssert.AreEqual(new[] { "acc.name" }, result.RelatedFindColumns.ToArray());
        }

        [TestMethod]
        public void Parse_ConditionWithEntityName_IsRelatedFindColumn()
        {
            const string fetch = @"<fetch><entity name='cr123_project'>
  <filter type='or' isquickfindfields='1'>
    <condition attribute='cr123_name' operator='like' value='{0}' />
    <condition entityname='acc' attribute='name' operator='like' value='{0}' />
  </filter>
</entity></fetch>";

            var result = QuickFindViewParser.Parse("v", fetch, null);

            CollectionAssert.AreEqual(new[] { "cr123_name" }, result.FindColumns.ToArray());
            CollectionAssert.AreEqual(new[] { "acc.name" }, result.RelatedFindColumns.ToArray());
        }

        [TestMethod]
        public void Parse_WithoutQuickFindFlag_FallsBackToPlaceholderConditions()
        {
            const string fetch = @"<fetch><entity name='cr123_project'>
  <filter type='and'><condition attribute='statecode' operator='eq' value='0' /></filter>
  <filter type='or'>
    <condition attribute='cr123_name' operator='like' value='{0}' />
  </filter>
</entity></fetch>";

            var result = QuickFindViewParser.Parse("v", fetch, null);

            CollectionAssert.AreEqual(new[] { "cr123_name" }, result.FindColumns.ToArray());
        }

        [TestMethod]
        public void Parse_DuplicateConditions_AreListedOnce()
        {
            const string fetch = @"<fetch><entity name='x'><filter type='or' isquickfindfields='1'>
  <condition attribute='name' operator='like' value='{0}' />
  <condition attribute='name' operator='like' value='{0}' />
</filter></entity></fetch>";

            Assert.AreEqual(1, QuickFindViewParser.Parse("v", fetch, null).FindColumns.Count);
        }

        [TestMethod]
        public void Parse_InvalidXml_ReturnsError()
        {
            var result = QuickFindViewParser.Parse("v", "<fetch><entity", null);

            Assert.IsNotNull(result.Error);
            Assert.AreEqual(0, result.FindColumns.Count);
        }

        [TestMethod]
        public void Parse_EmptyFetchXml_ReturnsError()
        {
            Assert.IsNotNull(QuickFindViewParser.Parse("v", " ", null).Error);
        }
    }
}
