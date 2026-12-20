using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Ui
{
    /// <summary>
    /// Which tables are listed and ticked in the scope panel. Tables of the ticked solutions are ticked by default. Pure.
    /// </summary>
    public sealed class TableSelection
    {
        private readonly ScopeData scope;
        private readonly HashSet<Guid> untickedIds = new HashSet<Guid>();
        private HashSet<Guid> solutionTableIds = new HashSet<Guid>();
        private List<TableSummary> solutionTables = new List<TableSummary>();

        /// <summary>Creates the selection; no solution is ticked.</summary>
        public TableSelection(ScopeData scope)
        {
            this.scope = scope ?? throw new ArgumentNullException(nameof(scope));
        }

        /// <summary>False to leave out the tables whose origin is <see cref="ComponentOrigin.Managed"/>.</summary>
        public bool IncludeManaged { get; set; } = true;

        /// <summary>Text searched in logical and display names. It filters the list, not the scan.</summary>
        public string SearchText { get; set; } = string.Empty;

        /// <summary>Number of table components of the ticked solutions that match no existing table.</summary>
        public int MissingTableCount => solutionTableIds.Count - solutionTables.Count;

        /// <summary>Number of tables that can be ticked, whatever the search text.</summary>
        public int AvailableCount => GetAvailable().Count();

        /// <summary>Changes the ticked solutions. Tables unticked by the user stay unticked.</summary>
        public void SetSolutions(IEnumerable<Guid> solutionIds)
        {
            solutionTableIds = new HashSet<Guid>(solutionIds.Where(scope.TableIdsBySolution.ContainsKey).SelectMany(id => scope.TableIdsBySolution[id]));
            solutionTables = scope.Tables
                .Where(t => solutionTableIds.Contains(t.MetadataId))
                .OrderBy(t => GetLabel(t), StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        /// <summary>Ticks or unticks tables.</summary>
        public void SetTicked(IEnumerable<Guid> tableIds, bool isTicked)
        {
            if (isTicked) untickedIds.ExceptWith(tableIds);
            else untickedIds.UnionWith(tableIds);
        }

        /// <summary>True when the table will be scanned.</summary>
        public bool IsTicked(Guid tableId) => !untickedIds.Contains(tableId);

        /// <summary>Returns the tables that match the search text, grouped by origin.</summary>
        public IList<IGrouping<ComponentOrigin, TableSummary>> GetListed()
        {
            var text = (SearchText ?? string.Empty).Trim();
            return GetAvailable()
                .Where(t => Contains(t.LogicalName, text) || Contains(t.DisplayName.Text, text))
                .GroupBy(t => t.Origin)
                .OrderBy(g => g.Key)
                .ToList();
        }

        /// <summary>Returns the ids of the tables to scan, including the ticked ones hidden by the search text.</summary>
        public IList<Guid> GetSelectedIds() => GetAvailable().Select(t => t.MetadataId).Where(IsTicked).ToList();

        /// <summary>Text of a table in the list.</summary>
        public static string GetLabel(TableSummary table)
        {
            return table.DisplayName.IsEmpty ? table.LogicalName : table.DisplayName.Text + " (" + table.LogicalName + ")";
        }

        private IEnumerable<TableSummary> GetAvailable() => solutionTables.Where(t => IncludeManaged || t.Origin != ComponentOrigin.Managed);

        private static bool Contains(string value, string text) => value != null && value.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0;
    }
}
