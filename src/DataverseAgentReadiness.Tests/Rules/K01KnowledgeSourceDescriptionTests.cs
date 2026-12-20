using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class K01KnowledgeSourceDescriptionTests
    {
        private readonly K01KnowledgeSourceDescription rule = new K01KnowledgeSourceDescription();

        [TestMethod]
        [DataRow(null, "no description")]
        [DataRow("  ", "no description")]
        [DataRow("Contracts", "has 9 characters; at least 50 are recommended")]
        public void EmptyOrShortDescription_IsReported(string description, string expected)
        {
            var source = SampleKnowledge.Source("Contracts", description, "mam_servicecontract");
            var finding = rule.Evaluate(source, RuleTester.Context());

            Assert.AreEqual(Severity.Medium, finding.Severity);
            Assert.AreEqual(source.Id, finding.KnowledgeSourceId);
            Assert.IsFalse(finding.IsEnvironment);
            StringAssert.Contains(finding.Message, expected);
        }

        [TestMethod]
        public void Description_PassesFrom50Characters()
        {
            Assert.IsNotNull(rule.Evaluate(SampleKnowledge.Source("x", new string('a', 49)), RuleTester.Context()));
            Assert.IsNull(rule.Evaluate(SampleKnowledge.Source("x", new string('a', 50)), RuleTester.Context()));
        }

        [TestMethod]
        public void UnreadableSources_AreNotEvaluated()
        {
            Assert.IsNotNull(rule.GetNotEvaluatedReason(RuleTester.Context()));
            Assert.IsNull(rule.GetNotEvaluatedReason(new RuleContext(new RuleSettings(), null, new KnowledgeInfo())));
        }
    }
}
