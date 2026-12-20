using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Collectors.Dataverse;
using DataverseAgentReadiness.Export;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Scoring;
using DataverseAgentReadiness.Settings;
using DataverseAgentReadiness.Ui;
using McTools.Xrm.Connection;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Tooling.Connector;
using XrmToolBox.Extensibility;
using XrmToolBox.Extensibility.UserControls;

namespace DataverseAgentReadiness
{
    /// <summary>
    /// Main user interface. Loads the solutions, scans the selected tables and shows scores and findings.
    /// </summary>
    public partial class MainControl : PluginControlBase
    {
        private const string StartMessage = "Click Load solutions, tick one or more solutions, then click Scan.";

        private readonly SettingsStore store = new SettingsStore();
        private readonly PluginSettings settings;

        private bool isCancelling;

        /// <summary>Creates the control.</summary>
        public MainControl()
        {
            InitializeComponent();
            resultsPanel.ShowMessage(StartMessage);

            settings = store.Load();
            scopePanel.IncludeSystemColumns = settings.IncludeSystemColumns;
            Load += OnLoad;

            foreach (ReportFormat format in Enum.GetValues(typeof(ReportFormat)))
                tsbExport.DropDownItems.Add(new ToolStripMenuItem(format.ToString().ToUpperInvariant(), null, OnExportClick) { Name = "tsmExport" + format, Tag = format });
        }

        private void OnCloseClick(object sender, EventArgs e)
        {
            CloseTool();
        }

        private void OnLoad(object sender, EventArgs e)
        {
            if (store.LoadError == null) return;

            LogWarning("The settings file could not be read: {0}", store.LoadError);
            Notification.Message = "The settings file could not be read, so the default settings are used. Saving the settings replaces the file.";
            Notification.Type = NotificationType.Warning;
            Notification.CanBeClosed = true;
            Notification.SetVisible(true);
        }

        private void OnSettingsClick(object sender, EventArgs e)
        {
            using (var form = new SettingsForm(settings.ToRuleSettings()))
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;

                settings.SetRules(form.Rules);
                settings.IncludeSystemColumns = scopePanel.IncludeSystemColumns;
            }

            try
            {
                store.Save(settings);
                Notification.SetVisible(false);
            }
            catch (Exception ex)
            {
                LogError("Saving the settings failed: {0}", ex);
                ShowErrorDialog(ex, "The settings are used until you close the tool, but they could not be saved");
            }
        }

        private void OnExportClick(object sender, EventArgs e)
        {
            var scan = resultsPanel.Scan;
            if (scan == null) return;

            var format = (ReportFormat)((ToolStripItem)sender).Tag;
            using (var dialog = CreateExportDialog(scan, format))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) Export(scan, format, dialog.FileName);
            }
        }

        /// <summary>Opens in the Documents folder: reports hold environment data and must not land in the last folder used, such as a repository.</summary>
        internal static SaveFileDialog CreateExportDialog(ScanResult scan, ReportFormat format)
        {
            var extension = ReportFile.GetExtension(format);
            return new SaveFileDialog
            {
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                FileName = ReportFile.GetName(scan, format),
                DefaultExt = extension,
                Filter = format.ToString().ToUpperInvariant() + " file|*." + extension
            };
        }

        private void Export(ScanResult scan, ReportFormat format, string path)
        {
            WorkAsync(new WorkAsyncInfo
            {
                Message = "Exporting...",
                Work = (worker, args) => ReportFile.Write(scan, format, path, GetType().Assembly.GetName().Version.ToString()),
                PostWorkCallBack = args =>
                {
                    if (args.Error != null)
                    {
                        LogError("Export failed: {0}", args.Error);
                        ShowErrorDialog(args.Error);
                        return;
                    }

                    LogInfo("Report saved: {0}", Path.GetFileName(path));
                    Notification.Message = "Report saved: " + path;
                    Notification.Type = NotificationType.Success;
                    Notification.CanBeClosed = true;
                    Notification.SetVisible(true);
                }
            });
        }

        /// <summary>Remembers the options and solutions of a scan. A failure must not stop the scan.</summary>
        private void RememberChoices()
        {
            try
            {
                store.SaveSolutions(ConnectionDetail?.ConnectionId, scopePanel.TickedSolutions);
                if (settings.IncludeSystemColumns == scopePanel.IncludeSystemColumns) return;

                settings.IncludeSystemColumns = scopePanel.IncludeSystemColumns;

                // A file that could not be read is replaced only when the user saves the settings.
                if (store.LoadError == null) store.Save(settings);
            }
            catch (Exception ex)
            {
                LogWarning("The choices of the scan could not be saved: {0}", ex.Message);
            }
        }

        private void OnHelpClick(object sender, EventArgs e)
        {
            Process.Start(ProjectLinks.HelpUrl);
        }

        private void OnLoadSolutionsClick(object sender, EventArgs e)
        {
            ExecuteMethod(LoadSolutions);
        }

        private void OnScanClick(object sender, EventArgs e)
        {
            ExecuteMethod(Scan);
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            // A second CancelWorker() call fails because XrmToolBox has already removed its progress panel.
            tsbCancel.Enabled = false;
            isCancelling = true;
            CancelWorker();
            SetWorkingMessage("Cancelling after the current table...");
        }

        private void SetScanning(bool isScanning)
        {
            isCancelling = false;
            tsbCancel.Enabled = isScanning;
            tsbScan.Enabled = !isScanning;
            tsbLoadSolutions.Enabled = !isScanning;
            scopePanel.Enabled = !isScanning;
            tsbExport.Enabled = !isScanning && resultsPanel.Scan != null;
        }

        /// <summary>Another environment was connected: its solutions and results must not be mixed with the previous ones.</summary>
        public override void UpdateConnection(IOrganizationService newService, ConnectionDetail detail, string actionName, object parameter)
        {
            scopePanel.SetScope(new ScopeData());
            resultsPanel.ShowMessage(StartMessage);
            lblStatus.Text = "No scan yet";
            tsbExport.Enabled = false;
            tsbScan.Enabled = false;

            // May run the action the user clicked before connecting, so it comes last.
            base.UpdateConnection(newService, detail, actionName, parameter);
        }

        private CrmServiceClient GetServiceClient()
        {
            return Service as CrmServiceClient ?? ConnectionDetail?.ServiceClient;
        }

        private void LoadSolutions()
        {
            var rules = settings.ToRuleSettings();
            WorkAsync(new WorkAsyncInfo
            {
                Message = "Loading solutions and tables...",
                Work = (worker, args) => args.Result = new ScopeLoader(
                    new DataverseSolutionCollector(Service),
                    new DataverseMetadataCollector(Service),
                    new DataversePublisherCollector(Service),
                    rules).Load(),
                PostWorkCallBack = args =>
                {
                    if (args.Error != null)
                    {
                        LogError("Loading solutions failed: {0}", args.Error);
                        ShowErrorDialog(args.Error);
                        return;
                    }

                    var scope = (ScopeData)args.Result;
                    scopePanel.SetScope(scope);
                    scopePanel.TickSolutions(store.LoadSolutions(ConnectionDetail?.ConnectionId));
                    tsbScan.Enabled = scope.Solutions.Count > 0;
                    LogInfo("{0} solutions and {1} tables loaded.", scope.Solutions.Count, scope.Tables.Count);
                }
            });
        }

        private void Scan()
        {
            var tableIds = scopePanel.GetSelectedTableIds();
            if (tableIds.Count == 0)
            {
                resultsPanel.ShowMessage("Tick at least one solution and one table, then click Scan.");
                tsbExport.Enabled = false;
                return;
            }

            RememberChoices();
            var rules = settings.ToRuleSettings();
            rules.IncludeSystemColumns = scopePanel.IncludeSystemColumns;
            var missingTableCount = scopePanel.MissingTableCount;
            var url = ConnectionDetail?.WebApplicationUrl;

            SetScanning(true);
            WorkAsync(new WorkAsyncInfo
            {
                Message = "Scanning...",
                IsCancelable = true,
                Work = (worker, args) =>
                {
                    var collector = new ScanCollector(
                        new DataverseMetadataCollector(Service),
                        new DataverseQuickFindCollector(Service),
                        new DataverseSearchStatusCollector(Service, new CrmServiceClientWebApi(GetServiceClient())),
                        new DataversePublisherCollector(Service),
                        new DataverseKnowledgeCollector(Service));

                    var result = collector.Collect(
                        tableIds,
                        (percent, message) => worker.ReportProgress(percent, message),
                        () => worker.CancellationPending);
                    result.MissingTableCount += missingTableCount;
                    if (result.Environment != null) result.Environment.Url = url;
                    new RuleEngine(rules).Evaluate(result);
                    new ScoreCalculator(rules).Calculate(result);
                    args.Result = result;
                },
                ProgressChanged = args =>
                {
                    if (!isCancelling) SetWorkingMessage(args.UserState as string);
                },
                PostWorkCallBack = args =>
                {
                    SetScanning(false);
                    if (args.Error != null)
                    {
                        LogError("Scan failed: {0}", args.Error);
                        ShowErrorDialog(args.Error);
                        return;
                    }

                    var scan = (ScanResult)args.Result;
                    resultsPanel.ShowScan(scan);
                    tsbExport.Enabled = true;
                    lblStatus.Text = ScoreFormatter.FormatStatus(scan);
                    lblStatus.ToolTipText = lblStatus.Text;
                    LogInfo("Scanned {0} of {1} tables in {2}; score {3}; {4} finding(s); {5} item(s) not evaluated; cancelled: {6}.",
                        scan.Tables.Count, scan.RequestedTableCount, scan.Duration, scan.Score.Value, scan.Findings.Count, scan.Issues.Count, scan.WasCancelled);
                }
            });
        }
    }
}
