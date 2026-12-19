using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class OriginClassifierTests
    {
        /// <summary>Publishers as found in a real trial environment, plus an ISV.</summary>
        private static readonly PublisherInfo[] Publishers =
        {
            new PublisherInfo { UniqueName = "MicrosoftCorporation", FriendlyName = "MicrosoftCorporation" },
            new PublisherInfo { UniqueName = "MAMLAB", FriendlyName = "MAM Lab", Prefix = "mam" },
            new PublisherInfo { UniqueName = "dynamics365customerengagement", FriendlyName = "Dynamics 365", Prefix = "msdynce" },
            new PublisherInfo { UniqueName = "microsoftdynamicslabs", FriendlyName = "Microsoft", Prefix = "msa" },
            new PublisherInfo { UniqueName = "contosoisv", FriendlyName = "Contoso", Prefix = "cto" }
        };

        [TestMethod]
        [DataRow("account", false, true, ComponentOrigin.Microsoft)]
        [DataRow("aaduser", true, true, ComponentOrigin.Microsoft)]
        [DataRow("workqueue", true, true, ComponentOrigin.Microsoft)]
        [DataRow("workflowmetadata", true, true, ComponentOrigin.Microsoft)]
        [DataRow("msdynce_botcontent", true, true, ComponentOrigin.Microsoft)]
        [DataRow("mspcat_catalogsubmissionfiles", true, true, ComponentOrigin.Microsoft)]
        [DataRow("msa_table", true, true, ComponentOrigin.Microsoft)]
        [DataRow("sa_suggestedaction", true, true, ComponentOrigin.Microsoft)]
        [DataRow("iconblobid", true, false, ComponentOrigin.Microsoft)]
        [DataRow("msdyn_imageid", true, false, ComponentOrigin.Microsoft)]
        [DataRow("bot_conversationtranscriptid", true, false, ComponentOrigin.Microsoft)]
        [DataRow("cto_invoice", true, true, ComponentOrigin.Managed)]
        [DataRow("mam_prj1", true, true, ComponentOrigin.Managed)]
        [DataRow("mam_prj1", true, false, ComponentOrigin.Customer)]
        public void Classify_UsesPublishersAndKnownPrefixes(string name, bool isCustom, bool isManaged, ComponentOrigin expected)
        {
            var classifier = new OriginClassifier(new RuleSettings().MicrosoftPrefixes, Publishers);

            Assert.AreEqual(expected, classifier.Classify(name, isCustom, isManaged));
        }

        [TestMethod]
        public void Classify_RecognisesNewMicrosoftPublisherByName()
        {
            var publishers = new[] { new PublisherInfo { UniqueName = "x", FriendlyName = "Microsoft Something New", Prefix = "msnew" } };

            Assert.AreEqual(ComponentOrigin.Microsoft, new OriginClassifier(new string[0], publishers).Classify("msnew_table", true, true));
        }

        [TestMethod]
        [DataRow(true, ComponentOrigin.Microsoft)]
        [DataRow(false, ComponentOrigin.Customer)]
        public void Classify_PrefixOfNoPublisher_IsMicrosoftOnlyWhenManaged(bool isManaged, ComponentOrigin expected)
        {
            Assert.AreEqual(expected, new OriginClassifier(new string[0], Publishers).Classify("zzz_table", true, isManaged));
        }

        [TestMethod]
        public void Classify_WithoutPublishers_KeepsUnknownManagedPrefixAsManaged()
        {
            Assert.AreEqual(ComponentOrigin.Managed, new OriginClassifier(new string[0], null).Classify("cto_invoice", true, true));
        }

        [TestMethod]
        public void Classify_WithoutPublishers_StillUsesKnownPrefixes()
        {
            Assert.AreEqual(ComponentOrigin.Microsoft, new OriginClassifier(new RuleSettings().MicrosoftPrefixes, null).Classify("msdyn_table", true, true));
        }
    }
}
