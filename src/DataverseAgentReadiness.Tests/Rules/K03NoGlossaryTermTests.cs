using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class K03NoGlossaryTermTests
    {
        private readonly K03NoGlossaryTerm rule = new K03NoGlossaryTerm();
        private readonly KnowledgeSource source = SampleKnowledge.Source("Contracts", SampleKnowledge.GoodDescription, "mam_servicecontract");

        [TestMethod]
        public void SourceWithoutGlossaryTerm_IsReportedForInformation()
        {
            var finding = rule.Evaluate(source, Context(SampleKnowledge.Info(source)));

            Assert.AreEqual(Severity.Info, finding.Severity);
            Assert.AreEqual(source.Id, finding.KnowledgeSourceId);
            Assert.AreEqual("This knowledge source has no glossary terms. They are optional and not available for every knowledge source.", finding.Message);
        }

        [TestMethod]
        public void SourceWithAGlossaryTerm_Passes()
        {
            var knowledge = SampleKnowledge.Info(source);
            knowledge.GlossaryTermCounts[source.Id] = 1;

            Assert.IsNull(rule.Evaluate(source, Context(knowledge)));
        }

        [TestMethod]
        public void UnreadableGlossary_IsNotEvaluated()
        {
            var knowledge = SampleKnowledge.Info(source);
            knowledge.GlossaryTermCounts = null;

            Assert.AreEqual("The glossary terms could not be read.", rule.GetNotEvaluatedReason(Context(knowledge)));
        }

        private static RuleContext Context(KnowledgeInfo knowledge) => new RuleContext(new RuleSettings(), null, knowledge);
    }
}
