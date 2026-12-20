using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Export
{
    /// <summary>Format of a report.</summary>
    public enum ReportFormat
    {
        /// <summary>HTML page.</summary>
        Html,
        /// <summary>CSV file, one row per finding.</summary>
        Csv,
        /// <summary>JSON file with the full result.</summary>
        Json
    }

    /// <summary>Names and writes the report files.</summary>
    public static class ReportFile
    {
        /// <summary>Returns a name with the environment and the local time of the scan, marked as partial when the scan was cancelled.</summary>
        public static string GetName(ScanResult scan, ReportFormat format)
        {
            var name = "AgentReadiness_" + scan.Environment?.OrganizationName + "_"
                + scan.StartedOnUtc.ToLocalTime().ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture)
                + (scan.WasCancelled ? "_partial" : string.Empty);
            var invalid = Path.GetInvalidFileNameChars();
            return string.Concat(name.Select(c => invalid.Contains(c) ? '-' : c)) + "." + GetExtension(format);
        }

        /// <summary>Returns the file extension of a format, without the dot.</summary>
        public static string GetExtension(ReportFormat format) => format.ToString().ToLowerInvariant();

        /// <summary>Writes a report, in UTF-8. The CSV file has a byte order mark, without which Excel misreads accents.</summary>
        public static void Write(ScanResult scan, ReportFormat format, string path, string toolVersion)
        {
            File.WriteAllText(path, CreateText(scan, format, toolVersion), new UTF8Encoding(format == ReportFormat.Csv));
        }

        private static string CreateText(ScanResult scan, ReportFormat format, string toolVersion)
        {
            switch (format)
            {
                case ReportFormat.Html: return HtmlExporter.Export(scan, toolVersion);
                case ReportFormat.Csv: return CsvExporter.Export(scan);
                case ReportFormat.Json: return JsonExporter.Export(scan, toolVersion);
                default: throw new ArgumentOutOfRangeException(nameof(format));
            }
        }
    }
}
