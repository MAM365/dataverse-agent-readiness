using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Collectors.Dataverse;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Ui;
using Microsoft.Xrm.Tooling.Connector;
using XrmToolBox.Extensibility;

namespace DataverseAgentReadiness
{
    /// <summary>
    /// Main user interface. Milestone M1: load solutions, collect metadata and show a text summary.
    /// </summary>
    public partial class MainControl : PluginControlBase
    {
        private bool isCancelling;

        /// <summary>Creates the control.</summary>
        public MainControl()
        {
            InitializeComponent();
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

        private void OnCollectClick(object sender, EventArgs e)
        {
            ExecuteMethod(Collect);
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            // A second CancelWorker() call fails because XrmToolBox has already removed its progress panel.
            tsbCancel.Enabled = false;
            isCancelling = true;
            CancelWorker();
            SetWorkingMessage("Cancelling after the current table...");
        }

        private void SetCollecting(bool isCollecting)
        {
            isCancelling = false;
            tsbCancel.Enabled = isCollecting;
            tsbCollect.Enabled = !isCollecting;
            tsbLoadSolutions.Enabled = !isCollecting;
            lstSolutions.Enabled = !isCollecting;
        }

        private CrmServiceClient GetServiceClient()
        {
            return Service as CrmServiceClient ?? ConnectionDetail?.ServiceClient;
        }

        private void LoadSolutions()
        {
            WorkAsync(new WorkAsyncInfo
            {
                Message = "Loading solutions...",
                Work = (worker, args) => args.Result = new DataverseSolutionCollector(Service).GetSolutions(),
                PostWorkCallBack = args =>
                {
                    if (args.Error != null)
                    {
                        LogError("Loading solutions failed: {0}", args.Error);
                        ShowErrorDialog(args.Error);
                        return;
                    }

                    var solutions = (IList<SolutionInfo>)args.Result;
                    lstSolutions.Items.Clear();
                    foreach (var solution in solutions)
                        lstSolutions.Items.Add(solution);

                    tsbCollect.Enabled = solutions.Count > 0;
                    LogInfo("{0} solutions loaded.", solutions.Count);
                }
            });
        }

        private void Collect()
        {
            var solutionIds = lstSolutions.CheckedItems.Cast<SolutionInfo>().Select(s => s.Id).ToList();
            if (solutionIds.Count == 0)
            {
                txtSummary.Text = "Tick at least one solution, then click Collect.";
                return;
            }

            SetCollecting(true);
            WorkAsync(new WorkAsyncInfo
            {
                Message = "Collecting metadata...",
                IsCancelable = true,
                Work = (worker, args) =>
                {
                    var tableIds = new DataverseSolutionCollector(Service).GetTableIds(solutionIds);
                    var collector = new ScanCollector(
                        new DataverseMetadataCollector(Service),
                        new DataverseQuickFindCollector(Service),
                        new DataverseSearchStatusCollector(Service, new CrmServiceClientWebApi(GetServiceClient())));

                    args.Result = collector.Collect(
                        tableIds,
                        (percent, message) => worker.ReportProgress(percent, message),
                        () => worker.CancellationPending);
                },
                ProgressChanged = args =>
                {
                    if (!isCancelling) SetWorkingMessage(args.UserState as string);
                },
                PostWorkCallBack = args =>
                {
                    SetCollecting(false);
                    if (args.Error != null)
                    {
                        LogError("Collection failed: {0}", args.Error);
                        ShowErrorDialog(args.Error);
                        return;
                    }

                    var scan = (ScanResult)args.Result;
                    txtSummary.Text = ScanSummaryFormatter.Format(scan);
                    LogInfo("Collected {0} of {1} tables in {2}; {3} item(s) not evaluated; cancelled: {4}.",
                        scan.Tables.Count, scan.RequestedTableCount, scan.Duration, scan.Issues.Count, scan.WasCancelled);
                }
            });
        }
    }
}
