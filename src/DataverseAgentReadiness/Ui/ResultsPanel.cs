using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Ui
{
    /// <summary>Right panel: environment score, Tables grid, findings of the selected table, suggested descriptions, environment findings and text details.</summary>
    internal sealed class ResultsPanel : UserControl
    {
        private readonly Label lblScore = CreateHeaderLabel("lblScore");
        private readonly Label lblSensitive = CreateHeaderLabel("lblSensitive");
        private readonly Label lblSensitiveNotIndexed = CreateHeaderLabel("lblSensitiveNotIndexed");
        private readonly Label lblEnvironmentFindings = CreateHeaderLabel("lblEnvironmentFindings");
        private readonly DataGridView gridTables = CreateGrid("gridTables", "Tables");
        private readonly Label lblTable = new Label { Name = "lblTable", AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(3, 5, 3, 5) };
        private readonly DataGridView gridFindings = CreateGrid("gridFindings", "Findings of the selected table");
        private readonly DataGridView gridEnvironment = CreateGrid("gridEnvironment", "Environment findings and items not evaluated");
        private readonly TextBox txtSummary = new TextBox
        {
            Name = "txtSummary", AccessibleName = "Details", Dock = DockStyle.Fill, Font = new Font("Consolas", 9F), Multiline = true,
            ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false
        };
        private readonly TabPage tabFindings = new TabPage("Findings");
        private readonly TabPage tabEnvironment = new TabPage("Environment");
        private readonly TabPage tabFix = new TabPage("Fix");
        private readonly Bitmap shield = new Icon(SystemIcons.Shield, 16, 16).ToBitmap();

        private ScanResult scan;

        public ResultsPanel()
        {
            AddTableColumns();
            AddFindingColumns(gridFindings);
            AddFindingColumns(gridEnvironment);

            tabFindings.Controls.Add(gridFindings);
            tabFindings.Controls.Add(lblTable);
            tabEnvironment.Controls.Add(gridEnvironment);
            var tabDetails = new TabPage("Details");
            tabDetails.Controls.Add(txtSummary);

            var tabs = new TabControl { Name = "tabs", Dock = DockStyle.Fill };
            tabFix.Controls.Add(Fix);
            tabs.TabPages.AddRange(new[] { tabFindings, tabFix, tabEnvironment, tabDetails });

            var split = new SplitContainer { Orientation = Orientation.Horizontal, Size = new Size(600, 500), SplitterDistance = 260, Dock = DockStyle.Fill };
            split.Panel1.Controls.Add(gridTables);
            split.Panel2.Controls.Add(tabs);

            var header = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(3) };
            lblScore.Font = new Font(Font.FontFamily, 14F, FontStyle.Bold);
            lblSensitive.Font = lblSensitiveNotIndexed.Font = new Font(Font.FontFamily, 10F, FontStyle.Bold);
            header.Controls.AddRange(new Control[] { lblScore, lblSensitive, lblSensitiveNotIndexed, lblEnvironmentFindings });

            Controls.Add(split);
            Controls.Add(header);

            gridTables.SelectionChanged += (sender, e) => ShowSelectedTable();
        }

        /// <summary>Review of the suggested descriptions.</summary>
        public FixPanel Fix { get; } = new FixPanel { Name = "fixPanel", Dock = DockStyle.Fill };

        /// <summary>The scan shown; null when a message is shown instead.</summary>
        public ScanResult Scan => scan;

        /// <summary>Clears the results and shows a message instead.</summary>
        public void ShowMessage(string message)
        {
            scan = null;
            gridTables.Rows.Clear();
            gridFindings.Rows.Clear();
            gridEnvironment.Rows.Clear();
            txtSummary.Clear();
            lblTable.Text = string.Empty;
            tabFindings.Text = "Findings";
            tabEnvironment.Text = "Environment";
            Fix.Clear();
            tabFix.Text = "Fix";
            lblScore.Text = message;
            lblScore.BackColor = Color.Empty;
            lblSensitive.Visible = false;
            lblSensitiveNotIndexed.Visible = false;
            lblEnvironmentFindings.Visible = false;
        }

        /// <summary>Shows the results of a scan.</summary>
        /// <param name="result">Scan.</param>
        /// <param name="keepSuggestions">True to keep the suggestions that were not written.</param>
        public void ShowScan(ScanResult result, bool keepSuggestions = false)
        {
            // Filling the grid selects its first row; the findings are shown once, at the end.
            scan = null;

            lblScore.Text = ScoreFormatter.FormatEnvironment(result);
            lblScore.BackColor = GetColor(result.Score.Band);
            var sensitive = ScoreFormatter.FormatSensitiveColumns(result);
            lblSensitive.Text = sensitive[0];
            lblSensitive.BackColor = (result.Score.ExposedSensitiveColumnCount ?? result.Score.SensitiveColumnCount) > 0 ? GetColor(ScoreBand.NotReady) : Color.Empty;
            lblSensitive.Visible = true;
            lblSensitiveNotIndexed.Text = sensitive.Count > 1 ? sensitive[1] : string.Empty;
            lblSensitiveNotIndexed.BackColor = result.Score.NonIndexedSensitiveColumnCount > 0 ? GetColor(ScoreBand.PartiallyReady) : Color.Empty;
            lblSensitiveNotIndexed.Visible = sensitive.Count > 1;

            var environmentFindings = result.Findings.Where(f => f.IsEnvironment).ToList();
            lblEnvironmentFindings.Text = string.Join(Environment.NewLine, environmentFindings.Select(f => f.RuleId + " " + f.Severity + ": " + f.Message));
            lblEnvironmentFindings.Visible = environmentFindings.Count > 0;

            FillTables(ResultRows.GetTables(result));
            var environmentRows = ResultRows.GetEnvironment(result);
            FillFindings(gridEnvironment, environmentRows);
            tabEnvironment.Text = "Environment (" + environmentRows.Count + ")";
            txtSummary.Text = ScanSummaryFormatter.Format(result);

            if (keepSuggestions) Fix.UpdateScan(result);
            else Fix.ShowScan(result);
            tabFix.Text = "Fix (" + Fix.ItemCount + ")";

            scan = result;
            ShowSelectedTable();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) shield.Dispose();
            base.Dispose(disposing);
        }

        private void ShowSelectedTable()
        {
            if (scan == null) return;

            var table = gridTables.SelectedRows.Count == 0 ? null : ((TableRow)gridTables.SelectedRows[0].Tag).Table;
            var rows = table == null ? new List<FindingRow>() : ResultRows.GetFindings(scan, table);
            lblTable.Text = table == null ? string.Empty : ScoreFormatter.FormatTable(table);
            tabFindings.Text = "Findings (" + rows.Count + ")";
            FillFindings(gridFindings, rows);
        }

        private void AddTableColumns()
        {
            AddTextColumn(gridTables, "Table", 170);
            AddTextColumn(gridTables, "Logical name", 170);
            AddTextColumn(gridTables, "Score", 50);
            AddTextColumn(gridTables, "Readiness", 95);
            AddTextColumn(gridTables, "High", 45);
            AddTextColumn(gridTables, "Medium", 55);
            AddTextColumn(gridTables, "Low", 45);

            var shieldColumn = new DataGridViewImageColumn { HeaderText = string.Empty, ToolTipText = "Potentially sensitive columns (C06)", Width = 24, Resizable = DataGridViewTriState.False };
            shieldColumn.DefaultCellStyle.NullValue = null;
            gridTables.Columns.Add(shieldColumn);

            AddTextColumn(gridTables, "Sensitive", 65);
            AddTextColumn(gridTables, "Dataverse search", 110);
            AddTextColumn(gridTables, "Agent knowledge", 105);
            AddTextColumn(gridTables, "Origin", 75);
        }

        private static void AddFindingColumns(DataGridView grid)
        {
            AddTextColumn(grid, "Rule", 45);
            AddTextColumn(grid, "Severity", 65);
            AddTextColumn(grid, "Object", 160);
            AddTextColumn(grid, "Message", 360, 60);
            AddTextColumn(grid, "Remediation", 240, 40);
            AddTextColumn(grid, "Fixable", 80);
        }

        private static void AddTextColumn(DataGridView grid, string header, int width, int fillWeight = 0)
        {
            var column = new DataGridViewTextBoxColumn { HeaderText = header, Width = width };
            if (fillWeight > 0)
            {
                column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                column.FillWeight = fillWeight;
                column.MinimumWidth = 150;
                column.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            }

            grid.Columns.Add(column);
        }

        private void FillTables(IEnumerable<TableRow> tables)
        {
            ReplaceRows(gridTables, tables, (row, table) =>
            {
                var score = table.Table.Score;
                row.Tag = table;
                row.SetValues(table.Table.DisplayName.Text, table.Table.LogicalName, score.Value, ScoreFormatter.FormatBand(score.Band), table.High, table.Medium, table.Low,
                    score.SensitiveColumnCount > 0 ? shield : null, score.SensitiveColumnCount, table.SearchStatus, table.Knowledge, table.Table.Origin.ToString());
                if (score.Band == ScoreBand.NotScored) return;

                // The band color stays visible on the selected row.
                foreach (var style in new[] { row.Cells[2].Style, row.Cells[3].Style })
                {
                    style.BackColor = style.SelectionBackColor = GetColor(score.Band);
                    style.ForeColor = style.SelectionForeColor = Color.Black;
                }
            });
        }

        private static void FillFindings(DataGridView grid, IEnumerable<FindingRow> findings)
        {
            ReplaceRows(grid, findings, (row, finding) =>
                row.SetValues(finding.RuleId, finding.Severity, finding.Object, finding.Message, finding.Remediation, finding.Fixable));
        }

        private static void ReplaceRows<T>(DataGridView grid, IEnumerable<T> items, Action<DataGridViewRow, T> fill)
        {
            var rows = items.Select(item =>
            {
                var row = new DataGridViewRow();
                row.CreateCells(grid);
                fill(row, item);
                return row;
            }).ToArray();

            grid.Rows.Clear();
            grid.Rows.AddRange(rows);

            // Rows come in their default order, so no header may keep its sort arrow.
            foreach (DataGridViewColumn column in grid.Columns)
                column.HeaderCell.SortGlyphDirection = SortOrder.None;
        }

        private static Color GetColor(ScoreBand band)
        {
            switch (band)
            {
                case ScoreBand.NotReady: return Color.FromArgb(255, 205, 210);
                case ScoreBand.PartiallyReady: return Color.FromArgb(255, 224, 178);
                case ScoreBand.AgentReady: return Color.FromArgb(200, 230, 201);
                default: return Color.Empty;
            }
        }

        private static Label CreateHeaderLabel(string name) => new Label { Name = name, AutoSize = true, Padding = new Padding(3), Margin = new Padding(2) };

        private static DataGridView CreateGrid(string name, string accessibleName)
        {
            return new DataGridView
            {
                Name = name, AccessibleName = accessibleName, Dock = DockStyle.Fill, ReadOnly = true, MultiSelect = false, StandardTab = true,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, BackgroundColor = SystemColors.Window, BorderStyle = BorderStyle.None,
                AutoSizeRowsMode = name == "gridTables" ? DataGridViewAutoSizeRowsMode.None : DataGridViewAutoSizeRowsMode.AllCells
            };
        }
    }
}
