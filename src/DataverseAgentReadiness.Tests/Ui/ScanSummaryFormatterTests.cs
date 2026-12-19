using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Ui;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Ui
{
    [TestClass]
    public class ScanSummaryFormatterTests
    {
        [TestMethod]
        public void Format_IncludesTableQuickFindSearchAndIssues()
        {
            var search = new SearchStatusInfo { Status = SearchProvisioningStatus.Provisioned, RawStatus = "provisioned" };
            search.Tables["cr123_project"] = new SearchTableStatus { LogicalName = "cr123_project", EntityStatus = "EntitySyncComplete" };
            var table = new TableInfo
            {
                LogicalName = "cr123_project",
                DisplayName = new LocalizedText("Project", 1033),
                QuickFind = new QuickFindInfo { Exists = true, ViewName = "Quick Find Active Projects", FindColumns = { "cr123_name" } }
            };
            var scan = new ScanResult { Environment = new EnvironmentInfo { OrganizationName = "Contoso", BaseLanguageCode = 1033 }, SearchStatus = search };
            scan.Tables.Add(table);
            scan.Issues.Add(new CollectionIssue { Scope = "cr123_other", Message = "Access denied" });

            var text = ScanSummaryFormatter.Format(scan);

            StringAssert.Contains(text, "Environment: Contoso (base language 1033)");
            StringAssert.Contains(text, "Dataverse search: Provisioned");
            StringAssert.Contains(text, "cr123_project - Project");
            StringAssert.Contains(text, "Description: (empty)");
            StringAssert.Contains(text, "Find columns: cr123_name");
            StringAssert.Contains(text, "Search index: EntitySyncComplete");
            StringAssert.Contains(text, "cr123_other: Access denied");
        }

        [TestMethod]
        public void Format_SearchNotProvisioned_IsANormalStatus()
        {
            var text = ScanSummaryFormatter.Format(new ScanResult { SearchStatus = new SearchStatusInfo { Status = SearchProvisioningStatus.NotProvisioned } });

            StringAssert.Contains(text, "Dataverse search: not provisioned in this environment");
            Assert.IsFalse(text.Contains("Not evaluated"));
        }

        [TestMethod]
        public void Format_ShowsOriginAndFindingsBySeverity()
        {
            var scan = new ScanResult();
            scan.Tables.Add(new TableInfo { LogicalName = "cr123_project", Origin = ComponentOrigin.Customer });
            scan.Findings.Add(new Finding { RuleId = "T09", Severity = Severity.High, Message = "No search." });
            scan.Findings.Add(new Finding { RuleId = "C02", Severity = Severity.Low, TableLogicalName = "cr123_project", ColumnLogicalName = "cr123_name", Message = "Too short." });
            scan.Findings.Add(new Finding { RuleId = "T01", Severity = Severity.High, TableLogicalName = "cr123_project", Message = "Empty." });

            var text = ScanSummaryFormatter.Format(scan);

            StringAssert.Contains(text, "Tables by origin: Customer 1");
            StringAssert.Contains(text, "Findings by rule: C02 1, T01 1, T09 1");
            StringAssert.Contains(text, "  T09 High: No search.");
            StringAssert.Contains(text, "cr123_project -  - Customer");
            Assert.IsTrue(text.IndexOf("T01 High: Empty.") < text.IndexOf("C02 Low cr123_name: Too short."));
        }

        [TestMethod]
        public void Format_MissingTables_AreReportedOnceAsACount()
        {
            var text = ScanSummaryFormatter.Format(new ScanResult { MissingTableCount = 139 });

            StringAssert.Contains(text, "Excluded: 139 solution component(s) that match no existing table");
            Assert.IsFalse(text.Contains("Not evaluated"));
        }

        [TestMethod]
        public void Format_ListsCustomColumnsWithTheirDescription()
        {
            var table = new TableInfo { LogicalName = "cr123_project" };
            table.Columns.Add(new ColumnInfo { LogicalName = "cr123_name", IsCustom = true, IsPrimaryName = true });
            table.Columns.Add(new ColumnInfo { LogicalName = "cr123_code", IsCustom = true, Description = new LocalizedText("Project code.", 1033) });
            table.Columns.Add(new ColumnInfo { LogicalName = "createdon" });
            var scan = new ScanResult { RequestedTableCount = 3, WasCancelled = true };
            scan.Tables.Add(table);

            var text = ScanSummaryFormatter.Format(scan);

            StringAssert.Contains(text, "Tables collected: 1 of 3 (cancelled, partial result)");
            StringAssert.Contains(text, "  Columns: 3, 2 without description");
            StringAssert.Contains(text, "Custom columns: 2, 1 without description");
            StringAssert.Contains(text, "cr123_name -  [primary name]: (empty)");
            StringAssert.Contains(text, "cr123_code - : \"Project code.\"");
        }
    }
}
