using System;
using System.Globalization;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Ui
{
    /// <summary>Texts about scores, shared by the header, the grids, the status bar and the summary. Pure.</summary>
    public static class ScoreFormatter
    {
        /// <summary>Returns the name of a band, always shown next to its color.</summary>
        public static string FormatBand(ScoreBand band)
        {
            switch (band)
            {
                case ScoreBand.NotReady: return "Not ready";
                case ScoreBand.PartiallyReady: return "Partially ready";
                case ScoreBand.AgentReady: return "Agent ready";
                default: return "Not scored";
            }
        }

        /// <summary>Returns e.g. "Environment score: 43 / 100 - Not ready", marked as partial when the scan was cancelled.</summary>
        public static string FormatEnvironment(ScanResult scan)
        {
            var score = scan.Score;
            return "Environment score: "
                + (score?.Value == null ? "Not scored" : score.Value + " / 100 - " + FormatBand(score.Band))
                + (scan.WasCancelled ? " (partial: scan cancelled)" : string.Empty);
        }

        /// <summary>Returns the number of C06 findings on all tables, scored or not.</summary>
        public static string FormatSensitiveColumns(ScanResult scan)
        {
            return "Potentially sensitive columns exposed to search: " + (scan.Score?.SensitiveColumnCount ?? 0);
        }

        /// <summary>Returns the status bar text: environment, duration, score and sensitive columns.</summary>
        public static string FormatStatus(ScanResult scan)
        {
            return scan.Environment?.OrganizationName
                + " | Scan duration: " + scan.Duration.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s"
                + " | " + FormatEnvironment(scan)
                + " | " + FormatSensitiveColumns(scan);
        }

        /// <summary>Explains the score of a table on one line.</summary>
        public static string FormatTable(TableInfo table)
        {
            var score = table.Score;
            if (score?.Value == null) return table.LogicalName + " - Not scored: no column in scope";

            return table.LogicalName + " - Score " + score.Value + " (" + FormatBand(score.Band) + "): "
                + "column descriptions " + FormatPart(score.DescriptionCoverage)
                + ", table description " + FormatPart(score.TableDescription)
                + ", naming " + FormatPart(score.Naming)
                + ", search readiness " + FormatPart(score.SearchReadiness)
                + ", knowledge " + FormatPart(score.Knowledge)
                + FormatCap(score.Cap);
        }

        private static string FormatCap(ScoreCap cap)
        {
            switch (cap)
            {
                case ScoreCap.NotIndexed: return ". Capped: table not indexed by Dataverse search";
                case ScoreCap.SearchNotProvisioned: return ". Capped: Dataverse search not provisioned";
                case ScoreCap.SensitiveColumns: return ". Capped: sensitive columns exposed to search";
                default: return string.Empty;
            }
        }

        private static string FormatPart(double? value)
        {
            return value.HasValue ? Math.Round(value.Value, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture) : "n/a";
        }
    }
}
