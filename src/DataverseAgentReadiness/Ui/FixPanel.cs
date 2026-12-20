using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DataverseAgentReadiness.Ai;
using DataverseAgentReadiness.Fix;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Ui
{
    /// <summary>Review of the suggested descriptions: current and suggested text side by side, nothing ticked at first. Writes nothing itself.</summary>
    internal sealed class FixPanel : UserControl
    {
        private const int SelectColumn = 0;
        private const int SuggestionColumn = 6;
        private const int LengthColumn = 7;
        private const int AcceptColumn = 8;

        private readonly ComboBox cmbLanguage = new ComboBox { Name = "cmbLanguage", AccessibleName = "Language of the descriptions", DropDownStyle = ComboBoxStyle.DropDownList, Width = 190, DisplayMember = "Value", ValueMember = "Key" };
        private readonly Button btnSelectEmpty = CreateButton("btnSelectEmpty", "Select all empty");
        private readonly Button btnClear = CreateButton("btnClear", "Clear selection");
        private readonly Button btnPreview = CreateButton("btnPreview", "Preview request");
        private readonly Button btnGenerate = CreateButton("btnGenerate", "Generate");
        private readonly Button btnAcceptNew = CreateButton("btnAcceptNew", "Accept all new");
        private readonly Button btnApply = CreateButton("btnApply", "Apply accepted...");
        private readonly Button btnPublish = CreateButton("btnPublish", "Publish again");
        private readonly Label lblCounts = new Label { Name = "lblCounts", AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(3) };
        private readonly DataGridView grid;

        private ScanResult scan;
        private IList<FixItem> items = new List<FixItem>();
        private int languageCode;
        private bool isFilling;

        public FixPanel()
        {
            grid = new DataGridView
            {
                Name = "gridFix", AccessibleName = "Descriptions to review", Dock = DockStyle.Fill, MultiSelect = false, StandardTab = true,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false, RowHeadersVisible = false,
                BackgroundColor = SystemColors.Window, BorderStyle = BorderStyle.None, AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCells
            };
            AddCheckColumn("Select", "Tick to ask for a suggestion");
            AddTextColumn("Status", 130);
            AddTextColumn("Table", 120);
            AddTextColumn("Object", 130);
            AddTextColumn("Rules", 60);
            AddTextColumn("Current description", 0);
            AddTextColumn("Suggested description (editable)", 0).ReadOnly = false;
            AddTextColumn("Length", 50);
            AddCheckColumn("Accept", "Tick to accept the suggested description");

            var header = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(2) };
            header.Controls.Add(new Label { Text = "Language:", AutoSize = true, Margin = new Padding(3, 8, 0, 3) });
            header.Controls.AddRange(new Control[] { cmbLanguage, btnSelectEmpty, btnClear, btnPreview, btnGenerate, btnAcceptNew, btnApply, btnPublish });
            btnPublish.Visible = false;
            cmbLanguage.Margin = new Padding(3, 4, 3, 3);

            Controls.Add(grid);
            Controls.Add(lblCounts);
            Controls.Add(header);

            cmbLanguage.SelectedIndexChanged += (sender, e) => ChangeLanguage();
            btnSelectEmpty.Click += (sender, e) => Change(i => i.IsSelected |= i.State == FixState.Empty);
            btnClear.Click += (sender, e) => Change(i => i.IsSelected = false);
            btnAcceptNew.Click += (sender, e) => Change(i => i.IsAccepted |= i.State == FixState.Empty && i.ProposedText.Length > 0);
            btnPreview.Click += (sender, e) => PreviewRequested?.Invoke(this, EventArgs.Empty);
            btnGenerate.Click += (sender, e) => GenerateRequested?.Invoke(this, EventArgs.Empty);
            btnApply.Click += (sender, e) => ApplyRequested?.Invoke(this, EventArgs.Empty);
            btnPublish.Click += (sender, e) => PublishRequested?.Invoke(this, EventArgs.Empty);
            grid.CurrentCellDirtyStateChanged += (sender, e) =>
            {
                if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewCheckBoxCell) grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            grid.CellValueChanged += OnCellValueChanged;
            Clear();
        }

        /// <summary>The user wants to see what would be sent.</summary>
        public event EventHandler PreviewRequested;

        /// <summary>The user wants suggestions for the selected items.</summary>
        public event EventHandler GenerateRequested;

        /// <summary>The user wants to write the accepted descriptions; they must still confirm.</summary>
        public event EventHandler ApplyRequested;

        /// <summary>The user wants to publish again what was saved but not published.</summary>
        public event EventHandler PublishRequested;

        /// <summary>True to offer to publish again.</summary>
        public bool CanPublish
        {
            set => btnPublish.Visible = value;
        }

        /// <summary>Asks a yes/no question; replaced in tests.</summary>
        public Func<string, bool> Confirm { get; set; } = question => MessageBox.Show(question, Plugin.PluginName, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        /// <summary>LCID of the language of the descriptions.</summary>
        public int LanguageCode => languageCode;

        /// <summary>Items the user wants suggestions for.</summary>
        public IList<FixItem> SelectedItems
        {
            get
            {
                grid.EndEdit();
                return items.Where(i => i.IsSelected).ToList();
            }
        }

        /// <summary>Returns the accepted descriptions that would change something.</summary>
        public IList<DescriptionChange> GetAcceptedChanges()
        {
            grid.EndEdit();
            return items.Where(CanApply).Select(i => new DescriptionChange(i, languageCode)).ToList();
        }

        /// <summary>Number of descriptions listed.</summary>
        public int ItemCount => items.Count;

        /// <summary>True when there are suggestions, which a new scan would discard.</summary>
        public bool HasSuggestions => items.Any(i => i.ProposedText.Length > 0);

        /// <summary>Removes everything.</summary>
        public void Clear()
        {
            scan = null;
            isFilling = true;
            cmbLanguage.DataSource = null;
            isFilling = false;
            Enabled = false;
            ShowItems(new List<FixItem>());
        }

        /// <summary>Lists the descriptions to improve in the base language of the environment.</summary>
        public void ShowScan(ScanResult result)
        {
            scan = result;
            languageCode = result.Environment?.BaseLanguageCode ?? 0;
            isFilling = true;
            cmbLanguage.DataSource = new[] { languageCode }
                .Concat(result.Environment?.LanguageCodes ?? new int[0]).Distinct()
                .Select(code => new KeyValuePair<int, string>(code, PromptBuilder.GetLanguageName(code) + (code == languageCode ? " - base" : string.Empty)))
                .ToList();
            isFilling = false;
            Enabled = true;
            ShowItems(FixItemBuilder.Build(result, languageCode));
        }

        /// <summary>Lists the descriptions again after some were written. The other suggestions stay, but must be accepted again.</summary>
        public void UpdateScan(ScanResult result)
        {
            var previous = items;
            scan = result;
            var updated = FixItemBuilder.Build(result, languageCode);
            foreach (var item in updated)
            {
                var old = previous.FirstOrDefault(i => i.Table.LogicalName == item.Table.LogicalName && i.Column?.LogicalName == item.Column?.LogicalName);
                if (old == null || old.CurrentText != item.CurrentText || item.State == FixState.CannotUpdate) continue;

                item.ProposedText = old.ProposedText;
                item.IsSelected = old.IsSelected;
            }

            ShowItems(updated);
        }

        /// <summary>Shows new suggestions. They replace the previous ones and must be accepted again.</summary>
        public void ShowSuggestions(IDictionary<FixItem, string> suggestions)
        {
            foreach (var suggestion in suggestions)
            {
                suggestion.Key.ProposedText = suggestion.Value;
                suggestion.Key.IsAccepted = false;
                suggestion.Key.IsSelected = false;
            }

            RefreshRows();
        }

        private void ChangeLanguage()
        {
            if (isFilling || scan == null || !(cmbLanguage.SelectedValue is int code) || code == languageCode) return;

            if (HasSuggestions && !Confirm("Changing the language removes the current suggestions. Continue?"))
            {
                cmbLanguage.SelectedValue = languageCode;
                return;
            }

            languageCode = code;
            ShowItems(FixItemBuilder.Build(scan, languageCode));
        }

        private void Change(Action<FixItem> change)
        {
            grid.EndEdit();
            foreach (var item in items.Where(i => i.State != FixState.CannotUpdate)) change(item);
            RefreshRows();
        }

        private void ShowItems(IList<FixItem> newItems)
        {
            items = newItems;
            grid.Rows.Clear();
            grid.Rows.AddRange(items.Select(item =>
            {
                var row = new DataGridViewRow { Tag = item };
                row.CreateCells(grid);
                return row;
            }).ToArray());
            foreach (DataGridViewColumn column in grid.Columns) column.HeaderCell.SortGlyphDirection = SortOrder.None;
            RefreshRows();
        }

        private void RefreshRows()
        {
            isFilling = true;
            foreach (DataGridViewRow row in grid.Rows) FillRow(row);
            isFilling = false;
            ShowCounts();
        }

        private static void FillRow(DataGridViewRow row)
        {
            var item = (FixItem)row.Tag;
            var isBlocked = item.State == FixState.CannotUpdate;
            row.SetValues(item.IsSelected, FormatState(item), item.Table.LogicalName, item.Column?.LogicalName ?? "Table", item.RuleIds, item.CurrentText,
                item.ProposedText, item.ProposedText.Length == 0 ? (object)null : item.ProposedText.Length, item.IsAccepted);
            row.Cells[SelectColumn].ReadOnly = isBlocked;
            row.Cells[SuggestionColumn].ReadOnly = isBlocked;
            row.Cells[AcceptColumn].ReadOnly = isBlocked || item.ProposedText.Length == 0;
            row.Cells[LengthColumn].Style.ForeColor = item.ProposedText.Length > PromptBuilder.MaxDescriptionLength ? Color.Firebrick : Color.Empty;
            row.DefaultCellStyle.ForeColor = isBlocked ? SystemColors.GrayText : Color.Empty;
            row.DefaultCellStyle.BackColor = item.State == FixState.ReplacesText ? Color.FromArgb(255, 243, 224) : Color.Empty;
        }

        private void OnCellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (isFilling || e.RowIndex < 0) return;

            var row = grid.Rows[e.RowIndex];
            var item = (FixItem)row.Tag;
            switch (e.ColumnIndex)
            {
                case SelectColumn:
                    item.IsSelected = item.State != FixState.CannotUpdate && Equals(row.Cells[SelectColumn].Value, true);
                    break;
                case SuggestionColumn:
                    item.ProposedText = ((string)row.Cells[SuggestionColumn].Value ?? string.Empty).Trim();
                    item.IsAccepted &= item.ProposedText.Length > 0;
                    break;
                case AcceptColumn:
                    item.IsAccepted = item.ProposedText.Length > 0 && Equals(row.Cells[AcceptColumn].Value, true);
                    break;
                default:
                    return;
            }

            isFilling = true;
            FillRow(row);
            isFilling = false;
            ShowCounts();
        }

        private void ShowCounts()
        {
            lblCounts.Text = "Empty: " + items.Count(i => i.State == FixState.Empty)
                + " | Replaces existing text: " + items.Count(i => i.State == FixState.ReplacesText)
                + " | Cannot update: " + items.Count(i => i.State == FixState.CannotUpdate)
                + " | Selected: " + items.Count(i => i.IsSelected)
                + " | Suggested: " + items.Count(i => i.ProposedText.Length > 0)
                + " | Accepted: " + items.Count(i => i.IsAccepted)
                + ". Nothing is written before you confirm.";
            btnPreview.Enabled = btnGenerate.Enabled = items.Any(i => i.IsSelected);
            btnApply.Enabled = items.Any(CanApply);
            btnAcceptNew.Enabled = items.Any(i => i.State == FixState.Empty && i.ProposedText.Length > 0);
        }

        private static bool CanApply(FixItem item)
        {
            return item.IsAccepted && item.State != FixState.CannotUpdate && item.ProposedText.Length > 0 && item.ProposedText != item.CurrentText;
        }

        private static string FormatState(FixItem item)
        {
            switch (item.State)
            {
                case FixState.Empty: return "Empty";
                case FixState.ReplacesText: return "Replaces existing text";
                default: return "Cannot update: " + item.BlockedReason;
            }
        }

        private DataGridViewColumn AddTextColumn(string header, int width)
        {
            var column = new DataGridViewTextBoxColumn { HeaderText = header, ReadOnly = true };
            if (width > 0)
            {
                column.Width = width;
            }
            else
            {
                column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                column.MinimumWidth = 150;
                column.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            }

            grid.Columns.Add(column);
            return column;
        }

        private void AddCheckColumn(string header, string toolTip)
        {
            grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = header, ToolTipText = toolTip, Width = 50 });
        }

        private static Button CreateButton(string name, string text) => new Button { Name = name, Text = text, AutoSize = true };
    }
}
