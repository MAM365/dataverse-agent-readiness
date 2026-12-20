using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;

namespace DataverseAgentReadiness.Tests.Rules
{
    /// <summary>Shortcuts to run one rule with the default settings.</summary>
    internal static class RuleTester
    {
        public static RuleContext Context(SearchStatusInfo searchStatus = null) => new RuleContext(new RuleSettings(), searchStatus);

        public static RuleContext Context(SearchProvisioningStatus status) => Context(new SearchStatusInfo { Status = status });

        public static Finding Check(this ITableRule rule, TableInfo table) => rule.Evaluate(table, Context(SampleTables.SearchStatus));

        public static Finding Check(this IColumnRule rule, ColumnInfo column)
        {
            return rule.Evaluate(new TableInfo { LogicalName = "cr123_project" }, column, Context(SampleTables.SearchStatus));
        }

        /// <summary>Returns the logical names of the columns the rule reports.</summary>
        public static string[] CheckColumns(this IColumnRule rule, TableInfo table, SearchStatusInfo searchStatus)
        {
            return table.Columns
                .Where(c => rule.Evaluate(table, c, Context(searchStatus)) != null)
                .Select(c => c.LogicalName)
                .ToArray();
        }

        public static string[] CheckColumns(this IColumnRule rule, TableInfo table) => CheckColumns(rule, table, SampleTables.SearchStatus);

        /// <summary>Runs the whole catalog, without knowledge source unless the scan has some, and returns "rule" or "rule column" for each finding.</summary>
        public static IList<string> RunAll(ScanResult scan)
        {
            if (scan.Knowledge == null) scan.Knowledge = new KnowledgeInfo();
            new RuleEngine(new RuleSettings()).Evaluate(scan);
            return scan.Findings
                .Select(f => f.ColumnLogicalName == null ? f.RuleId : f.RuleId + " " + f.ColumnLogicalName)
                .ToList();
        }
    }
}
