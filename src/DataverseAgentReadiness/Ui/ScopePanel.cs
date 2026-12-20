using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Ui
{
    /// <summary>Left panel: solutions, scan options, and the tables of the ticked solutions.</summary>
    internal sealed class ScopePanel : UserControl
    {
        private readonly CheckedListBox lstSolutions = new CheckedListBox { Name = "lstSolutions", AccessibleName = "Solutions", CheckOnClick = true, Dock = DockStyle.Fill, IntegralHeight = false, TabIndex = 1 };
        private readonly CheckBox chkSystemColumns = new CheckBox { Name = "chkSystemColumns", Text = "Include system columns (next scan)", AutoSize = true, TabIndex = 0 };
        private readonly CheckBox chkManagedTables = new CheckBox { Name = "chkManagedTables", Text = "Include managed tables (ISV)", AutoSize = true, Checked = true, TabIndex = 1 };
        private readonly TextBox txtSearch = new TextBox { Name = "txtSearch", AccessibleName = "Search tables", Dock = DockStyle.Fill, TabIndex = 3 };
        private readonly Label lblTables = new Label { Name = "lblTables", AutoSize = true, Margin = new Padding(3, 6, 3, 3) };
        private readonly TableTree treeTables = new TableTree { Name = "treeTables", AccessibleName = "Tables to scan", CheckBoxes = true, Dock = DockStyle.Fill, HideSelection = false, TabIndex = 4 };

        private TableSelection selection = new TableSelection(new ScopeData());
        private bool isUpdatingTree;

        public ScopePanel()
        {
            var options = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = Padding.Empty, TabIndex = 2 };
            options.Controls.Add(chkSystemColumns);
            options.Controls.Add(chkManagedTables);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            AddRow(layout, new Label { Text = "Solutions", AutoSize = true, Margin = new Padding(3, 6, 3, 3) }, new RowStyle());
            AddRow(layout, lstSolutions, new RowStyle(SizeType.Percent, 35));
            AddRow(layout, options, new RowStyle());
            AddRow(layout, lblTables, new RowStyle());
            AddRow(layout, new Label { Text = "Search tables (does not change what is scanned)", AutoSize = true }, new RowStyle());
            AddRow(layout, txtSearch, new RowStyle());
            AddRow(layout, treeTables, new RowStyle(SizeType.Percent, 65));
            Controls.Add(layout);

            lstSolutions.ItemCheck += OnSolutionCheck;
            chkManagedTables.CheckedChanged += (sender, e) =>
            {
                selection.IncludeManaged = chkManagedTables.Checked;
                RefreshTree();
            };
            txtSearch.TextChanged += (sender, e) =>
            {
                selection.SearchText = txtSearch.Text;
                RefreshTree();
            };
            treeTables.AfterCheck += OnTableCheck;
            UpdateCount();
        }

        /// <summary>True to apply the column rules to system columns too.</summary>
        public bool IncludeSystemColumns
        {
            get => chkSystemColumns.Checked;
            set => chkSystemColumns.Checked = value;
        }

        /// <summary>Unique names of the ticked solutions.</summary>
        public IList<string> TickedSolutions => lstSolutions.CheckedItems.Cast<SolutionInfo>().Select(s => s.UniqueName).ToList();

        /// <summary>Solutions and tables of the environment.</summary>
        public ScopeData Scope { get; private set; } = new ScopeData();

        /// <summary>Number of table components of the ticked solutions that match no existing table.</summary>
        public int MissingTableCount => selection.MissingTableCount;

        /// <summary>Returns the ids of the tables to scan.</summary>
        public IList<Guid> GetSelectedTableIds() => selection.GetSelectedIds();

        /// <summary>Shows the solutions of an environment; none is ticked.</summary>
        public void SetScope(ScopeData scope)
        {
            Scope = scope;
            selection = new TableSelection(scope) { IncludeManaged = chkManagedTables.Checked, SearchText = txtSearch.Text };
            lstSolutions.Items.Clear();
            foreach (var solution in scope.Solutions)
                lstSolutions.Items.Add(solution);
            RefreshTree();
        }

        /// <summary>Ticks the listed solutions that have one of these unique names.</summary>
        public void TickSolutions(ICollection<string> uniqueNames)
        {
            for (var i = 0; i < lstSolutions.Items.Count; i++)
            {
                if (uniqueNames.Contains(((SolutionInfo)lstSolutions.Items[i]).UniqueName)) lstSolutions.SetItemChecked(i, true);
            }
        }

        private static void AddRow(TableLayoutPanel layout, Control control, RowStyle style)
        {
            layout.RowStyles.Add(style);
            layout.Controls.Add(control, 0, layout.RowStyles.Count - 1);
        }

        private void OnSolutionCheck(object sender, ItemCheckEventArgs e)
        {
            // The event is raised before CheckedItems changes.
            var ticked = lstSolutions.CheckedIndices.Cast<int>().Where(i => i != e.Index).ToList();
            if (e.NewValue == CheckState.Checked) ticked.Add(e.Index);

            selection.SetSolutions(ticked.Select(i => ((SolutionInfo)lstSolutions.Items[i]).Id));
            RefreshTree();
        }

        private void RefreshTree()
        {
            isUpdatingTree = true;
            treeTables.BeginUpdate();
            treeTables.Nodes.Clear();
            foreach (var group in selection.GetListed())
            {
                var parent = new TreeNode(group.Key + " (" + group.Count() + ")");
                parent.Nodes.AddRange(group.Select(t => new TreeNode(TableSelection.GetLabel(t)) { Tag = t, Checked = selection.IsTicked(t.MetadataId) }).ToArray());
                parent.Checked = AreAllTicked(parent);
                treeTables.Nodes.Add(parent);

                // Microsoft tables are numerous: keep them collapsed unless the user searches.
                if (group.Key != ComponentOrigin.Microsoft || txtSearch.TextLength > 0) parent.Expand();
            }

            if (treeTables.Nodes.Count > 0) treeTables.Nodes[0].EnsureVisible();
            treeTables.EndUpdate();
            isUpdatingTree = false;
            UpdateCount();
        }

        private void OnTableCheck(object sender, TreeViewEventArgs e)
        {
            if (isUpdatingTree) return;

            isUpdatingTree = true;
            if (e.Node.Tag is TableSummary table)
            {
                selection.SetTicked(new[] { table.MetadataId }, e.Node.Checked);
                e.Node.Parent.Checked = AreAllTicked(e.Node.Parent);
            }
            else
            {
                foreach (TreeNode child in e.Node.Nodes)
                    child.Checked = e.Node.Checked;
                selection.SetTicked(e.Node.Nodes.Cast<TreeNode>().Select(n => ((TableSummary)n.Tag).MetadataId).ToList(), e.Node.Checked);
            }

            isUpdatingTree = false;
            UpdateCount();
        }

        private static bool AreAllTicked(TreeNode parent) => parent.Nodes.Cast<TreeNode>().All(n => n.Checked);

        private void UpdateCount()
        {
            lblTables.Text = "Tables: " + selection.GetSelectedIds().Count + " of " + selection.AvailableCount + " selected";
        }

        /// <summary>
        /// Tree that ignores double-clicks: Windows would change the displayed tick without raising the check event.
        /// </summary>
        private sealed class TableTree : TreeView
        {
            private const int LeftButtonDoubleClick = 0x0203;

            protected override void WndProc(ref Message m)
            {
                if (m.Msg != LeftButtonDoubleClick) base.WndProc(ref m);
            }
        }
    }
}
