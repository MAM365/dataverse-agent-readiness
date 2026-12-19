using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class T09SearchNotProvisionedTests
    {
        private readonly T09SearchNotProvisioned rule = new T09SearchNotProvisioned();

        [TestMethod]
        public void NotProvisionedLearnSample_IsReportedOnTheEnvironment()
        {
            var finding = rule.Evaluate(RuleTester.Context(SearchStatusParser.Parse(LearnSamples.SearchStatusNotProvisioned)));

            Assert.AreEqual("T09", finding.RuleId);
            Assert.AreEqual(Severity.High, finding.Severity);
            Assert.IsNull(finding.TableLogicalName);
        }

        [TestMethod]
        public void RealProvisionedSample_Passes()
        {
            Assert.IsNull(rule.Evaluate(RuleTester.Context(SampleTables.SearchStatus)));
        }

        [TestMethod]
        public void UnknownOrUnfinishedProvisioning_IsNotEvaluated()
        {
            Assert.IsNotNull(rule.GetNotEvaluatedReason(RuleTester.Context()));
            Assert.IsNotNull(rule.GetNotEvaluatedReason(RuleTester.Context(SearchProvisioningStatus.Unknown)));
            Assert.IsNotNull(rule.GetNotEvaluatedReason(RuleTester.Context(SearchProvisioningStatus.ProvisioningInProgress)));
            Assert.IsNull(rule.GetNotEvaluatedReason(RuleTester.Context(SearchProvisioningStatus.NotProvisioned)));
        }
    }
}
