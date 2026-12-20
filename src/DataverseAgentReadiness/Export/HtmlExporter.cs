using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Ui;

namespace DataverseAgentReadiness.Export
{
    /// <summary>Fills the HTML template. The result is one file without external resources; every value is encoded. Pure.</summary>
    public static class HtmlExporter
    {
        private const string TemplateName = "report.html";

        private static readonly Regex PlaceholderPattern = new Regex(@"\{\{(\w+)\}\}");

        /// <summary>Returns the HTML document.</summary>
        /// <param name="scan">Scan with findings and scores.</param>
        /// <param name="toolVersion">Version of the tool.</param>
        public static string Export(ScanResult scan, string toolVersion)
        {
            var findings = ReportFindings.Get(scan);
            var environment = scan.Environment?.OrganizationName;
            var values = new Dictionary<string, string>
            {
                ["Environment"] = Encode(environment),
                ["Url"] = CreateLink(scan.Environment?.Url),
                ["Date"] = scan.StartedOnUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC",
                ["Version"] = Encode(toolVersion),
                ["Partial"] = scan.WasCancelled
                    ? "<p class=\"partial\">Partial result: the scan was cancelled after " + scan.Tables.Count + " of " + scan.RequestedTableCount + " tables.</p>"
                    : string.Empty,
                ["Score"] = Encode(ScoreFormatter.FormatEnvironment(scan)),
                ["Band"] = GetClass(scan.Score?.Band),
                ["Sensitive"] = string.Concat(ScoreFormatter.FormatSensitiveColumns(scan).Select(line => "<li>" + Encode(line) + "</li>")),
                ["TableCount"] = scan.Tables.Count.ToString(CultureInfo.InvariantCulture),
                ["Tables"] = string.Concat(ResultRows.GetTables(scan).Select(CreateTableRow)),
                ["FindingCount"] = findings.Count.ToString(CultureInfo.InvariantCulture),
                ["Filters"] = string.Concat(findings.GroupBy(f => f.Finding.Severity).OrderByDescending(g => g.Key).Select(g => CreateFilter(g.Key, g.Count()))),
                ["Findings"] = string.Concat(findings.Select(CreateFindingRow)),
                ["NotEvaluated"] = CreateNotEvaluated(scan.Issues),
                ["Website"] = ProjectLinks.WebsiteUrl
            };

            // One pass only: a placeholder inside a description must not be replaced.
            return PlaceholderPattern.Replace(ReadTemplate(), match => values[match.Groups[1].Value]);
        }

        private static string CreateTableRow(TableRow row)
        {
            var score = row.Table.Score;
            return "<tr>" + Cell(row.Table.DisplayName.Text) + Cell(row.Table.LogicalName)
                + "<td class=\"number " + GetClass(score?.Band) + "\">" + score?.Value + "</td>"
                + "<td class=\"" + GetClass(score?.Band) + "\">" + Encode(ScoreFormatter.FormatBand(score?.Band ?? ScoreBand.NotScored)) + "</td>"
                + Number(row.High) + Number(row.Medium) + Number(row.Low) + Number(score?.SensitiveColumnCount ?? 0)
                + Cell(row.SearchStatus) + Cell(row.Knowledge) + Cell(ScoreFormatter.FormatCapReason(score?.Cap ?? ScoreCap.None)) + "</tr>\n";
        }

        private static string CreateFindingRow(ReportFinding row)
        {
            var finding = row.Finding;
            return "<tr data-severity=\"" + finding.Severity + "\"><td class=\"severity" + finding.Severity + "\">" + finding.Severity + "</td>"
                + Cell(finding.RuleId) + Cell(row.Table) + Cell(row.Object) + Cell(finding.Message) + Cell(finding.Remediation) + "</tr>\n";
        }

        private static string CreateFilter(Severity severity, int count)
        {
            return "<label><input type=\"checkbox\" value=\"" + severity + "\" checked> " + severity + " (" + count + ")</label>\n";
        }

        private static string CreateNotEvaluated(ICollection<CollectionIssue> issues)
        {
            return issues.Count == 0
                ? "<p>Everything was evaluated.</p>"
                : "<ul>" + string.Concat(issues.Select(i => "<li>" + Encode(i.Scope + ": " + i.Message) + "</li>")) + "</ul>";
        }

        private static string CreateLink(string url)
        {
            var isWebLink = Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
            return isWebLink ? "<a href=\"" + Encode(uri.AbsoluteUri) + "\">" + Encode(url) + "</a>" : Encode(url);
        }

        private static string GetClass(ScoreBand? band) => "band" + (band ?? ScoreBand.NotScored);

        private static string Cell(string text) => "<td>" + Encode(text) + "</td>";

        private static string Number(int value) => "<td class=\"number\">" + value.ToString(CultureInfo.InvariantCulture) + "</td>";

        private static string Encode(string text) => WebUtility.HtmlEncode(text ?? string.Empty);

        private static string ReadTemplate()
        {
            using (var stream = typeof(HtmlExporter).Assembly.GetManifestResourceStream(TemplateName))
            using (var reader = new StreamReader(stream))
                return reader.ReadToEnd();
        }
    }
}
