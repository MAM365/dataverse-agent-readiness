using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DataverseAgentReadiness.Export;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Scoring;
using DataverseAgentReadiness.Tests.Fixtures;
using DataverseAgentReadiness.Ui;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;

namespace DataverseAgentReadiness.Tests.Export
{
    [TestClass]
    public class ReportTests
    {
        private const string Headers =
            "Environment,Table,Object,Column,RuleId,Severity,Message,Remediation,Fixability,SensitiveColumnsExposedToSearch,SensitiveColumnsOnNonIndexedTables";

        [TestMethod]
        public void Csv_HasOneRowPerFindingWithTheCountersOnEachRow()
        {
            var scan = CreateScan();
            var lines = ReadLines(CsvExporter.Export(scan));

            Assert.AreEqual(Headers, lines[0]);
            Assert.AreEqual(scan.Findings.Count, lines.Length - 1);
            Assert.IsTrue(lines.Skip(1).All(l => l.StartsWith("Contoso,") && l.EndsWith(",3,0")));
        }

        [TestMethod]
        public void Csv_HasTheColumnNameOnlyForColumnFindings()
        {
            var text = CsvExporter.Export(CreateScan(SampleKnowledge.Info(SampleKnowledge.Source("All", "Short", "mam_prj1"))));

            StringAssert.Contains(text, "Contoso,mam_prj1,Column mam_iban,mam_iban,C01,High,");
            StringAssert.Contains(text, "Contoso,mam_prj1,Table,,T01,High,");
            StringAssert.Contains(text, "Contoso,mam_prj1,Knowledge source All (Dataverse search),,K01,Medium,");
            StringAssert.Contains(text, ",Ai,3,0\r\n");
            StringAssert.Contains(text, ",Manual,3,0\r\n");
        }

        [TestMethod]
        public void Json_KnowledgeFindings_HaveTheIdOfTheirSource()
        {
            var source = SampleKnowledge.Source("All", "Short", "mam_prj1");
            var findings = JObject.Parse(JsonExporter.Export(CreateScan(SampleKnowledge.Info(source)), "1.0"))["findings"];

            foreach (var ruleId in new[] { "K01", "K02", "K03" })
                Assert.AreEqual(source.Id.ToString(), (string)findings.Single(f => (string)f["ruleId"] == ruleId)["knowledgeSourceId"], ruleId);
            Assert.IsTrue(findings.Where(f => !((string)f["ruleId"]).StartsWith("K")).All(f => f["knowledgeSourceId"].Type == JTokenType.Null));
        }

        [TestMethod]
        public void SynonymFinding_OfATableInSeveralSources_HasNoSourceId()
        {
            var scan = CreateScan(SampleKnowledge.Info(SampleKnowledge.Source("A", "Short", "mam_prj1"), SampleKnowledge.Source("B", "Short", "mam_prj1")));

            Assert.IsNull(ReportFindings.Get(scan).Single(f => f.Finding.RuleId == "K02").KnowledgeSourceId);
        }

        [TestMethod]
        public void Csv_WithoutFindings_HasOnlyTheHeaders()
        {
            CollectionAssert.AreEqual(new[] { Headers }, ReadLines(CsvExporter.Export(new ScanResult())));
        }

        [TestMethod]
        public void Csv_EscapesSeparatorsQuotesAndFormulas()
        {
            var scan = new ScanResult
            {
                Findings =
                {
                    new Finding { RuleId = "T01", TableLogicalName = "a", Message = "Say \"hi\", then\nstop", Remediation = "=HYPERLINK(\"x\")" },
                    new Finding { RuleId = "T02", TableLogicalName = "b", Message = "@cmd", Remediation = "fine" }
                }
            };
            var text = CsvExporter.Export(scan);

            StringAssert.Contains(text, "\"Say \"\"hi\"\", then\nstop\",\"'=HYPERLINK(\"\"x\"\")\",None,,");
            StringAssert.Contains(text, "T02,Info,'@cmd,fine,None,,");
        }

        [TestMethod]
        public void FindingOfASharedSource_IsOneRowNamingItsScannedTables()
        {
            var scan = CreateScan(SampleKnowledge.Info(SampleKnowledge.Source("All", "Short", "mam_prj1", "mam_servicecontract", "contact")));
            var row = ReportFindings.Get(scan).Single(f => f.Finding.RuleId == "K01");

            Assert.AreEqual("mam_prj1; mam_servicecontract", row.Table);
            Assert.AreEqual("Knowledge source All (Dataverse search)", row.Object);
        }

        [TestMethod]
        public void Html_MatchesTheScreen()
        {
            var scan = CreateScan();
            var html = HtmlExporter.Export(scan, "1.2.3.4");

            StringAssert.Contains(html, ScoreFormatter.FormatEnvironment(scan));
            foreach (var line in ScoreFormatter.FormatSensitiveColumns(scan))
                StringAssert.Contains(html, line);
            StringAssert.Contains(html, "version 1.2.3.4");
            StringAssert.Contains(html, "<a href=\"https://contoso.example/\">https://contoso.example/</a>");
            foreach (var row in ResultRows.GetTables(scan))
            {
                var score = row.Table.Score;
                StringAssert.Contains(html, "<td>" + row.Table.LogicalName + "</td><td class=\"number band" + score.Band + "\">" + score.Value + "</td>");
            }

            Assert.AreEqual(scan.Findings.Count, Regex.Matches(html, "<tr data-severity=").Count);
            Assert.IsFalse(html.Contains("{{"), "A placeholder was not replaced.");
            Assert.IsFalse(html.Contains("Partial result"));
        }

        [TestMethod]
        public void Html_IsSelfContained()
        {
            var html = HtmlExporter.Export(CreateScan(), "1.0");

            Assert.IsFalse(Regex.IsMatch(html, @"\ssrc=|<link|@import|url\("), "The report loads an external resource.");
            StringAssert.Contains(html, "default-src 'none'");
        }

        [TestMethod]
        public void Html_EncodesEveryValueAndIgnoresPlaceholdersInData()
        {
            const string attack = "<script>alert(1)</script>{{Findings}}";
            var scan = CreateScan();
            scan.Environment.OrganizationName = attack;
            scan.Environment.Url = "javascript:alert(1)";
            scan.Tables[0].DisplayName = new LocalizedText(attack, 1033);
            scan.Findings[0].Message = attack;
            scan.Findings[0].Remediation = attack;
            scan.Issues.Add(new CollectionIssue { Scope = attack, Message = attack });
            var html = HtmlExporter.Export(scan, attack);

            Assert.IsFalse(html.Contains("<script>alert"));
            Assert.IsFalse(html.Contains("href=\"javascript"));
            StringAssert.Contains(html, "&lt;script&gt;alert(1)&lt;/script&gt;{{Findings}}");
        }

        [TestMethod]
        public void CancelledScan_IsMarkedAsPartial()
        {
            var scan = CreateScan();
            scan.WasCancelled = true;
            scan.RequestedTableCount = 10;

            StringAssert.Contains(HtmlExporter.Export(scan, "1.0"), "Partial result: the scan was cancelled after 3 of 10 tables.");
            Assert.IsTrue((bool)JObject.Parse(JsonExporter.Export(scan, "1.0"))["scan"]["isPartial"]);
            StringAssert.EndsWith(ReportFile.GetName(scan, ReportFormat.Csv), "_partial.csv");
        }

        [TestMethod]
        public void Json_HasTheVersionedFullResult()
        {
            var source = SampleKnowledge.Source("All", "Short", "mam_prj1");
            var scan = CreateScan(SampleKnowledge.Info(source).WithSynonyms(source, "mam_iban"));
            var json = JObject.Parse(JsonExporter.Export(scan, "1.2.3.4"));

            Assert.AreEqual("1.0", (string)json["schemaVersion"]);
            Assert.AreEqual("Contoso", (string)json["environment"]["name"]);
            Assert.AreEqual(scan.Score.Value, (int?)json["score"]["value"]);
            Assert.AreEqual(3, (int)json["sensitiveColumns"]["exposedToSearch"]);
            Assert.AreEqual(0, (int)json["sensitiveColumns"]["onNonIndexedTables"]);
            Assert.AreEqual(30, (int)json["settings"]["minimumTableDescriptionLength"]);
            Assert.AreEqual(scan.Findings.Count, json["findings"].Count());
            Assert.AreEqual(scan.Tables.Count, json["tables"].Count());

            var table = json["tables"].Single(t => (string)t["logicalName"] == "mam_prj1");
            Assert.AreEqual(0, (int)table["score"]["knowledge"]);
            Assert.AreEqual(SampleTables.Project().Columns.Count, table["columns"].Count());
            Assert.AreEqual("mam_iban", (string)json["knowledge"]["sources"][0]["tables"][0]["columnsWithSynonyms"][0]);
        }

        [TestMethod]
        public void EmptyScan_CanBeExported()
        {
            var scan = new ScanResult();

            StringAssert.Contains(HtmlExporter.Export(scan, "1.0"), "Not scored");
            Assert.AreEqual(JTokenType.Null, JObject.Parse(JsonExporter.Export(scan, "1.0"))["knowledge"].Type);
        }

        [TestMethod]
        public void ExportDialog_OpensInTheDocumentsFolder()
        {
            using (var dialog = MainControl.CreateExportDialog(CreateScan(), ReportFormat.Csv))
            {
                Assert.AreEqual(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), dialog.InitialDirectory);
                StringAssert.StartsWith(dialog.FileName, "AgentReadiness_Contoso_");
                Assert.AreEqual("csv", dialog.DefaultExt);
            }
        }

        [TestMethod]
        public void FileName_HasNoInvalidCharacter()
        {
            var scan = new ScanResult { Environment = new EnvironmentInfo { OrganizationName = "a/b:c" }, StartedOnUtc = new DateTime(2026, 1, 2, 3, 4, 0, DateTimeKind.Utc) };

            StringAssert.Matches(ReportFile.GetName(scan, ReportFormat.Html), new Regex(@"^AgentReadiness_a-b-c_\d{8}-\d{4}\.html$"));
        }

        [TestMethod]
        public void Files_AreUtf8AndOnlyCsvHasAByteOrderMark()
        {
            var path = Path.GetTempFileName();
            try
            {
                ReportFile.Write(CreateScan(), ReportFormat.Csv, path, "1.0");
                CollectionAssert.AreEqual(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(path).Take(3).ToArray());

                ReportFile.Write(CreateScan(), ReportFormat.Json, path, "1.0");
                Assert.AreEqual((byte)'{', File.ReadAllBytes(path)[0]);
            }
            finally
            {
                File.Delete(path);
            }
        }

        private static string[] ReadLines(string csv) => csv.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);

        private static ScanResult CreateScan(KnowledgeInfo knowledge = null)
        {
            var scan = new ScanResult
            {
                Environment = new EnvironmentInfo { OrganizationName = "Contoso", Url = "https://contoso.example/" },
                SearchStatus = SampleTables.SearchStatus,
                Knowledge = knowledge ?? new KnowledgeInfo(),
                Tables = { SampleTables.Account(), SampleTables.Project(), SampleTables.ServiceContract() }
            };
            new RuleEngine(new RuleSettings()).Evaluate(scan);
            new ScoreCalculator(new RuleSettings()).Calculate(scan);
            return scan;
        }
    }
}
