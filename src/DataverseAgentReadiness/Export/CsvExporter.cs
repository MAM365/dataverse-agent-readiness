using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Export
{
    /// <summary>Writes one row per finding. The sensitive column counters are repeated on every row. Pure.</summary>
    public static class CsvExporter
    {
        private const string FormulaStarts = "=+-@\t\r";

        private static readonly string[] Headers =
        {
            "Environment", "Table", "Object", "Column", "RuleId", "Severity", "Message", "Remediation", "Fixability",
            "SensitiveColumnsExposedToSearch", "SensitiveColumnsOnNonIndexedTables"
        };

        /// <summary>Returns the CSV text, with commas as separators. A counter that could not be evaluated is left empty.</summary>
        public static string Export(ScanResult scan)
        {
            var exposed = Format(scan.Score?.ExposedSensitiveColumnCount);
            var notIndexed = Format(scan.Score?.NonIndexedSensitiveColumnCount);

            var text = new StringBuilder();
            AppendRow(text, Headers);
            foreach (var row in ReportFindings.Get(scan))
            {
                AppendRow(text, new[]
                {
                    scan.Environment?.OrganizationName, row.Table, row.Object, row.Finding.ColumnLogicalName, row.Finding.RuleId, row.Finding.Severity.ToString(),
                    row.Finding.Message, row.Finding.Remediation, row.Finding.Fixability.ToString(), exposed, notIndexed
                });
            }

            return text.ToString();
        }

        private static string Format(int? count) => count?.ToString(CultureInfo.InvariantCulture);

        internal static void AppendRow(StringBuilder text, IEnumerable<string> values) => text.Append(string.Join(",", values.Select(Escape))).Append("\r\n");

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;

            // Excel runs a cell that starts with one of these characters as a formula.
            if (FormulaStarts.IndexOf(value[0]) >= 0) value = "'" + value;
            return value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
        }
    }
}
