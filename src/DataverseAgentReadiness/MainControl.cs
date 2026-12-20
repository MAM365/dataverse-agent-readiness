using System;
using System.Diagnostics;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Collectors.Dataverse;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Scoring;
using DataverseAgentReadiness.Ui;
using McTools.Xrm.Connection;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Tooling.Connector;
using XrmToolBox.Extensibility;

namespace DataverseAgentReadiness
{
    /// <summary>
    /// Main user interface. Loads the solutions, scans the selected tables and shows scores and findings.
    /// </summary>
    public partial class MainControl : PluginControlBase
    {
        private const string StartMessage = "Click Load solutions, tick one or more solutions, then click Scan.";

        private bool isCancelling;

        /// <summary>Creates the control.</summary>
        public MainControl()
        {
            InitializeComponent();
            resultsPanel.ShowMessage(StartMessage);
        }

        private void OnCloseClick(object sender, EventArgs e)
        {
            CloseTool();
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
        }

        /// <summary>Another environment was connected: its solutions and results must not be mixed with the previous ones.</summary>
        public override void UpdateConnection(IOrganizationService newService, ConnectionDetail detail, string actionName, object parameter)
        {
            scopePanel.SetScope(new ScopeData());
            resultsPanel.ShowMessage(StartMessage);
            lblStatus.Text = "No scan yet";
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
            WorkAsync(new WorkAsyncInfo
            {
                Message = "Loading solutions and tables...",
                Work = (worker, args) => args.Result = new ScopeLoader(
                    new DataverseSolutionCollector(Service),
                    new DataverseMetadataCollector(Service),
                    new DataversePublisherCollector(Service),
                    new RuleSettings()).Load(),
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
                return;
            }

            var settings = new RuleSettings { IncludeSystemColumns = scopePanel.IncludeSystemColumns };
            var missingTableCount = scopePanel.MissingTableCount;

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
                    new RuleEngine(settings).Evaluate(result);
                    new ScoreCalculator(settings).Calculate(result);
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
                    lblStatus.Text = ScoreFormatter.FormatStatus(scan);
                    LogInfo("Scanned {0} of {1} tables in {2}; score {3}; {4} finding(s); {5} item(s) not evaluated; cancelled: {6}.",
                        scan.Tables.Count, scan.RequestedTableCount, scan.Duration, scan.Score.Value, scan.Findings.Count, scan.Issues.Count, scan.WasCancelled);
                }
            });
        }
    }
}
