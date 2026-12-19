using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class T02TableDescriptionTooShortTests
    {
        private readonly T02TableDescriptionTooShort rule = new T02TableDescriptionTooShort();

        [TestMethod]
        [DataRow("Customer projects.", "18 characters")]
        [DataRow("12345678901234567890123456789", "29 characters")]
        [DataRow("SERVICE CONTRACT", "repeats the display name")]
        public void ShortOrRepeatedDescription_IsReported(string description, string expectedMessage)
        {
            var table = SampleTables.ServiceContract();
            table.Description = SampleTables.Text(description);

            StringAssert.Contains(rule.Check(table).Message, expectedMessage);
        }

        [TestMethod]
        public void LongDescriptionEqualToDisplayName_IsReported()
        {
            var table = SampleTables.ServiceContract();
            table.DisplayName = table.Description = SampleTables.Text("Service contracts signed with customers");

            Assert.IsNotNull(rule.Check(table));
        }

        [TestMethod]
        [DataRow("123456789012345678901234567890")]
        [DataRow("")]
        public void LongEnoughOrEmptyDescription_Passes(string description)
        {
            var table = SampleTables.ServiceContract();
            table.Description = SampleTables.Text(description);

            Assert.IsNull(rule.Check(table));
        }
    }
}
