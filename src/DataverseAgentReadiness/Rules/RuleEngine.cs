using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>
    /// Classifies the tables and columns of a scan, then runs the rules that apply to each of them. A rule that cannot be
    /// evaluated, or that fails, is recorded as "Not evaluated" and the others continue.
    /// </summary>
    public sealed class RuleEngine
    {
        private readonly IList<IRule> rules;
        private readonly RuleSettings settings;

        /// <summary>Creates an engine with every rule of the catalog.</summary>
        public RuleEngine(RuleSettings settings) : this(settings, CreateCatalog())
        {
        }

        /// <summary>Creates an engine with the given rules.</summary>
        public RuleEngine(RuleSettings settings, IEnumerable<IRule> rules)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.rules = (rules ?? throw new ArgumentNullException(nameof(rules))).ToList();
        }

        /// <summary>Returns one instance of every rule.</summary>
        public static IList<IRule> CreateCatalog()
        {
            return new IRule[]
            {
                new T01TableDescriptionEmpty(), new T02TableDescriptionTooShort(), new T03TableNameTechnical(),
                new T04ChangeTrackingDisabled(), new T05TableNotIndexed(), new T06TableCannotBeIndexed(),
                new T07QuickFindOnlyPrimaryName(), new T08UnsupportedFindColumns(), new T09SearchNotProvisioned(),
                new C01ColumnDescriptionEmpty(), new C02ColumnDescriptionTooShort(), new C03ColumnNameTechnical(),
                new C04AmbiguousValueWithoutDescription(), new C05ChoiceOptionsWithoutDescription(), new C06SensitiveColumnSearchable(),
                new K01KnowledgeSourceDescription(), new K02ColumnsWithoutSynonyms(), new K03NoGlossaryTerm()
            };
        }

        /// <summary>Sets the origin of every table and column, and fills <see cref="ScanResult.Findings"/>.</summary>
        public void Evaluate(ScanResult scan)
        {
            if (scan == null) throw new ArgumentNullException(nameof(scan));

            scan.Settings = settings;
            Classify(scan);
            var context = new RuleContext(settings, scan.SearchStatus, scan.Knowledge);

            foreach (var rule in rules)
            {
                var reason = rule.GetNotEvaluatedReason(context);
                if (reason != null)
                {
                    scan.Issues.Add(new CollectionIssue { Scope = rule.Id, Message = reason });
                    continue;
                }

                if (rule is IEnvironmentRule environmentRule)
                    Run(scan, rule.Id, null, null, () => environmentRule.Evaluate(context));

                if (rule is IKnowledgeSourceRule sourceRule)
                {
                    foreach (var source in context.Knowledge.Sources.Where(s => scan.Tables.Any(t => s.GetTables(t.LogicalName).Any())))
                        Run(scan, rule.Id, null, null, () => sourceRule.Evaluate(source, context), source);
                }

                foreach (var table in scan.Tables)
                    EvaluateTable(scan, table, rule, context);
            }
        }

        private void Classify(ScanResult scan)
        {
            var classifier = new OriginClassifier(settings.MicrosoftPrefixes, scan.Publishers);
            foreach (var table in scan.Tables)
            {
                table.Origin = classifier.Classify(table.LogicalName, table.IsCustom, table.IsManaged);
                foreach (var column in table.Columns)
                    column.Origin = classifier.Classify(column.LogicalName, column.IsCustom, column.IsManaged);
            }
        }

        private void EvaluateTable(ScanResult scan, TableInfo table, IRule rule, RuleContext context)
        {
            if (rule is ITableRule tableRule && TableScope.IsInScope(table, tableRule, settings))
                Run(scan, rule.Id, table, null, () => tableRule.Evaluate(table, context));

            if (rule is IKnowledgeTableRule knowledgeRule && context.IsUsedAsKnowledge(table))
                Run(scan, rule.Id, table, null, () => knowledgeRule.Evaluate(table, context));

            if (!(rule is IColumnRule columnRule)) return;

            foreach (var column in table.Columns)
            {
                if (columnRule.AppliesToAllReadableColumns ? ColumnScope.IsReadable(column) : ColumnScope.IsInScope(column, settings))
                    Run(scan, rule.Id, table, column, () => columnRule.Evaluate(table, column, context));
            }
        }

        private static void Run(ScanResult scan, string ruleId, TableInfo table, ColumnInfo column, Func<Finding> evaluate, KnowledgeSource source = null)
        {
            try
            {
                var finding = evaluate();
                if (finding != null) scan.Findings.Add(finding);
            }
            catch (Exception ex)
            {
                scan.Issues.Add(new CollectionIssue
                {
                    Scope = ruleId + (table == null ? string.Empty : " on " + table.LogicalName) + (column == null ? string.Empty : "." + column.LogicalName)
                        + (source == null ? string.Empty : " on knowledge source " + source.Name),
                    RuleId = ruleId,
                    TableLogicalName = table?.LogicalName,
                    ColumnLogicalName = column?.LogicalName,
                    KnowledgeSourceId = source?.Id,
                    Message = ex.Message
                });
            }
        }
    }
}
