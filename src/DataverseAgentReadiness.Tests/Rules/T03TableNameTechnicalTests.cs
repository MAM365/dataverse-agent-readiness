using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class T03TableNameTechnicalTests
    {
        private readonly T03TableNameTechnical rule = new T03TableNameTechnical();

        [TestMethod]
        public void RealTableNamedPrj1_IsReported()
        {
            StringAssert.Contains(rule.Check(SampleTables.Project()).Message, "\"prj1\"");
        }

        [TestMethod]
        public void PlaceholderName_IsReported()
        {
            var table = SampleTables.ServiceContract();
            table.DisplayName = SampleTables.Text("New Table");

            StringAssert.Contains(rule.Check(table).Message, "placeholder");
        }

        [TestMethod]
        public void BusinessName_Passes()
        {
            Assert.IsNull(rule.Check(SampleTables.ServiceContract()));
        }
    }
}
