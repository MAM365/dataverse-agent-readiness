using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class K02ColumnsWithoutSynonymsTests
    {
        private readonly K02ColumnsWithoutSynonyms rule = new K02ColumnsWithoutSynonyms();
        private readonly KnowledgeSource first = SampleKnowledge.Source("A", SampleKnowledge.GoodDescription, "mam_prj1");
        private readonly KnowledgeSource second = SampleKnowledge.Source("B", SampleKnowledge.GoodDescription, "MAM_prj1");

        [TestMethod]
        public void InScopeColumnsWithoutSynonyms_AreListedForInformation()
        {
            var finding = Evaluate(SampleKnowledge.Info(first).WithSynonyms(first, "mam_iban", "mam_stat"));

            Assert.AreEqual(Severity.Info, finding.Severity);
            Assert.AreEqual("mam_prj1", finding.TableLogicalName);
            Assert.AreEqual("No synonyms for: mam_amt_val, mam_newcolumn, mam_ref_code. Synonyms are optional and not available for every knowledge source.", finding.Message);
        }

        [TestMethod]
        public void SynonymsInAnySource_AreEnough()
        {
            var knowledge = SampleKnowledge.Info(first, second)
                .WithSynonyms(first, "mam_iban", "mam_stat", "mam_amt_val")
                .WithSynonyms(second, "mam_newcolumn", "mam_ref_code");

            Assert.IsNull(Evaluate(knowledge));
        }

        [TestMethod]
        public void UnreadableSynonyms_AreNotEvaluated()
        {
            var knowledge = SampleKnowledge.Info(first);
            Assert.IsNull(rule.GetNotEvaluatedReason(Context(knowledge)));

            knowledge.SynonymColumns = null;
            Assert.AreEqual("The synonyms could not be read.", rule.GetNotEvaluatedReason(Context(knowledge)));
        }

        private Finding Evaluate(KnowledgeInfo knowledge) => rule.Evaluate(SampleTables.Project(), Context(knowledge));

        private static RuleContext Context(KnowledgeInfo knowledge) => new RuleContext(new RuleSettings(), null, knowledge);
    }
}
