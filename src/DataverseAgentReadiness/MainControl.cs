using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using DataverseAgentReadiness.Ai;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Collectors.Dataverse;
using DataverseAgentReadiness.Export;
using DataverseAgentReadiness.Fix;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Scoring;
using DataverseAgentReadiness.Settings;
using DataverseAgentReadiness.Ui;
using McTools.Xrm.Connection;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Tooling.Connector;
using XrmToolBox.Extensibility;
using XrmToolBox.Extensibility.Interfaces;
using XrmToolBox.Extensibility.UserControls;

namespace DataverseAgentReadiness
{
    /// <summary>
    /// Main user interface. Loads the solutions, scans the selected tables and shows scores and findings.
    /// </summary>
    /// <remarks>
    /// XrmToolBox looks for the GitHub, help and about interfaces on this control, not on the exported <see cref="Plugin"/>:
    /// https://github.com/MscrmTools/XrmToolBox/blob/master/XrmToolBox/New/NewForm.Community.cs
    /// </remarks>
    public partial class MainControl : PluginControlBase, IGitHubPlugin, IHelpPlugin, IAboutPlugin
    {
        private const string StartMessage = "Click Load solutions, tick one or more solutions, then click Scan.";

        private readonly SettingsStore store = new SettingsStore();
        private readonly PluginSettings settings;

        private bool isCancelling;
        private string cancellingMessage;

        // Provider and model whose requests the user has already seen in this session.
        private string agreedDestination;

        // Descriptions saved in the connected environment whose table could not be published.
        private IList<ApplyResult> notPublished = new List<ApplyResult>();

        /// <summary>Creates the control.</summary>
        public MainControl()
        {
            InitializeComponent();
            resultsPanel.ShowMessage(StartMessage);

            settings = store.Load();
            scopePanel.IncludeSystemColumns = settings.IncludeSystemColumns;
            Load += OnLoad;
            resultsPanel.Fix.PreviewRequested += (sender, e) => ShowPreview(false);
            resultsPanel.Fix.ApplyRequested += (sender, e) => ConfirmApply();
            resultsPanel.Fix.PublishRequested += (sender, e) => PublishAgain();
            resultsPanel.Fix.GenerateRequested += (sender, e) => ShowPreview(true);

            foreach (ReportFormat format in Enum.GetValues(typeof(ReportFormat)))
                tsbExport.DropDownItems.Add(new ToolStripMenuItem(format.ToString().ToUpperInvariant(), null, OnExportClick) { Name = "tsmExport" + format, Tag = format });
        }

        /// <summary>Shows a window and waits for the answer; replaced in tests.</summary>
        internal Func<Form, DialogResult> ShowWindow { get; set; } = form => form.ShowDialog();

        /// <inheritdoc />
        public string RepositoryName => ProjectLinks.GitHubRepositoryName;

        /// <inheritdoc />
        public string UserName => ProjectLinks.GitHubUserName;

        /// <inheritdoc />
        public string HelpUrl => ProjectLinks.HelpUrl;

        /// <inheritdoc />
        public void ShowAboutDialog()
        {
            using (var form = new AboutForm()) ShowWindow(form);
        }

        // The dialog can open a public GitHub issue filled with the error, which may name the environment, so this is turned off.
        private void ShowError(Exception error, string heading = null) => ShowErrorDialog(error, heading, allownewissue: false);

        private void OnCloseClick(object sender, EventArgs e)
        {
            CloseTool();
        }

        private void OnLoad(object sender, EventArgs e)
        {
            if (store.LoadError == null) return;

            LogWarning("The settings file could not be read: {0}", store.LoadError);
            Notify(NotificationType.Warning, "The settings file could not be read, so the default settings are used. Saving the settings replaces the file.");
        }

        private void Notify(NotificationType type, string message)
        {
            Notification.Message = message;
            Notification.Type = type;
            Notification.CanBeClosed = true;
            Notification.SetVisible(true);
        }

        private void OnSettingsClick(object sender, EventArgs e)
        {
            using (var form = new SettingsForm(settings.ToRuleSettings(), settings.Ai))
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;

                settings.SetRules(form.Rules);
                settings.Ai = form.Ai;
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
                ShowError(ex, "The settings are used until you close the tool, but they could not be saved");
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
                        ShowError(args.Error);
                        return;
                    }

                    LogInfo("Report saved: {0}", Path.GetFileName(path));
                    Notify(NotificationType.Success, "Report saved: " + path);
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
            Process.Start(HelpUrl);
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
            SetWorkingMessage(cancellingMessage);
        }

        private void SetBusy(bool isBusy)
        {
            isCancelling = false;
            tsbCancel.Enabled = isBusy;
            tsbScan.Enabled = !isBusy;
            tsbLoadSolutions.Enabled = !isBusy;
            scopePanel.Enabled = !isBusy;
            tsbSettings.Enabled = !isBusy;
            resultsPanel.Fix.Enabled = !isBusy && resultsPanel.Scan != null;
            tsbExport.Enabled = !isBusy && resultsPanel.Scan != null;
        }

        /// <summary>Another environment was connected: its solutions and results must not be mixed with the previous ones.</summary>
        public override void UpdateConnection(IOrganizationService newService, ConnectionDetail detail, string actionName, object parameter)
        {
            SetNotPublished(new List<ApplyResult>());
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
                        ShowError(args.Error);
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

            if (resultsPanel.Fix.HasSuggestions && !resultsPanel.Fix.Confirm("A new scan removes the suggested descriptions. Continue?")) return;

            RememberChoices();
            var rules = settings.ToRuleSettings();
            rules.IncludeSystemColumns = scopePanel.IncludeSystemColumns;
            var missingTableCount = scopePanel.MissingTableCount;
            var url = ConnectionDetail?.WebApplicationUrl;

            cancellingMessage = "Cancelling after the current table...";
            SetBusy(true);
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
                    SetBusy(false);
                    if (args.Error != null)
                    {
                        LogError("Scan failed: {0}", args.Error);
                        ShowError(args.Error);
                        return;
                    }

                    var scan = (ScanResult)args.Result;
                    resultsPanel.ShowScan(scan);
                    resultsPanel.Fix.Enabled = true;
                    tsbExport.Enabled = true;
                    lblStatus.Text = ScoreFormatter.FormatStatus(scan);
                    lblStatus.ToolTipText = lblStatus.Text;
                    LogInfo("Scanned {0} of {1} tables in {2}; score {3}; {4} finding(s); {5} item(s) not evaluated; cancelled: {6}.",
                        scan.Tables.Count, scan.RequestedTableCount, scan.Duration, scan.Score.Value, scan.Findings.Count, scan.Issues.Count, scan.WasCancelled);
                }
            });
        }

        /// <summary>Shows the requests for the selected descriptions. Before the first call to a provider, the user must agree to send them.</summary>
        private void ShowPreview(bool isSending)
        {
            var ai = settings.Ai;
            var key = SecretProtector.Unprotect(ai?.ProtectedKey);
            if (ai?.GetRequestUrl() == null || string.IsNullOrWhiteSpace(ai.Model) || string.IsNullOrEmpty(key))
            {
                Notify(NotificationType.Warning, string.IsNullOrEmpty(ai?.ProtectedKey)
                    ? "Set up the AI provider first: Settings, tab AI."
                    : "The saved AI settings cannot be used by this Windows user. Enter them again: Settings, tab AI.");
                return;
            }

            var requests = PromptBuilder.Build(resultsPanel.Fix.SelectedItems, ai, resultsPanel.Fix.LanguageCode);
            if (requests.Count == 0) return;

            var destination = ai.GetRequestUrl() + " " + ai.Model;
            if (!isSending || destination != agreedDestination)
            {
                using (var form = new PreviewForm(RequestPreview.Format(requests, ai), isSending))
                {
                    if (form.ShowDialog(this) != DialogResult.OK) return;
                }

                agreedDestination = destination;
            }

            Generate(requests, ai, key);
        }

        /// <summary>Asks the AI provider for suggestions and shows them for review. Writes nothing to Dataverse.</summary>
        private void Generate(IList<DescriptionRequest> requests, AiSettings ai, string key)
        {
            var scan = resultsPanel.Scan;
            cancellingMessage = "Cancelling...";
            SetBusy(true);
            WorkAsync(new WorkAsyncInfo
            {
                Message = "Generating descriptions...",
                IsCancelable = true,
                Work = (worker, args) =>
                {
                    using (var client = new ChatClient(ai, key))
                        args.Result = new DescriptionGenerator(client).Generate(requests, message => worker.ReportProgress(0, message), () => worker.CancellationPending);
                },
                ProgressChanged = args =>
                {
                    if (!isCancelling) SetWorkingMessage(args.UserState as string);
                },
                PostWorkCallBack = args =>
                {
                    SetBusy(false);
                    if (args.Error != null)
                    {
                        LogError("Generating descriptions failed: {0}", args.Error);
                        ShowError(args.Error);
                        return;
                    }

                    var result = (GenerationResult)args.Result;
                    LogInfo("{0} description(s) suggested in {1} request(s); {2} error(s); cancelled: {3}.", result.Suggestions.Count, requests.Count, result.Errors.Count, result.WasCancelled);
                    foreach (var error in result.Errors) LogWarning("{0}", error);

                    // Another environment may have been connected in the meantime.
                    if (resultsPanel.Scan != scan) return;

                    resultsPanel.Fix.ShowSuggestions(result.Suggestions);
                    Notify(result.Errors.Count > 0 || result.WasCancelled ? NotificationType.Warning : NotificationType.Success,
                        result.Suggestions.Count + " of " + requests.Sum(r => r.Items.Count) + " descriptions suggested" + (result.WasCancelled ? " before you cancelled" : string.Empty)
                        + ". Review them in the Fix tab. " + string.Join(" ", result.Errors.Take(3)));
                }
            });
        }

        /// <summary>Shows what would be written. Nothing is written unless the user confirms.</summary>
        private void ConfirmApply()
        {
            var scan = resultsPanel.Scan;
            var changes = resultsPanel.Fix.GetAcceptedChanges();
            if (scan == null || changes.Count == 0) return;

            // The connection the user confirms is the one that is written to.
            var service = Service;
            string solution;
            using (var form = new ApplyForm(
                scan.Environment.OrganizationName + " - " + scan.Environment.Url, changes, scopePanel.Scope, scopePanel.TickedSolutions, owner => SaveBackup(owner, changes)))
            {
                if (ShowWindow(form) != DialogResult.OK || form.SolutionUniqueName == null || resultsPanel.Scan != scan) return;

                solution = form.SolutionUniqueName;
            }

            Write(scan, service, "Updating descriptions...", (writer, report, isCancelled) => writer.Apply(changes, solution, report, isCancelled));
        }

        private void PublishAgain()
        {
            var results = notPublished;
            var tables = string.Join(", ", results.Select(r => r.Change.TableName).Distinct());
            if (results.Count == 0 || !resultsPanel.Fix.Confirm("Publish " + tables + "? This also publishes the pending changes of other people on these tables.")) return;

            Write(resultsPanel.Scan, Service, "Publishing...", (writer, report, isCancelled) => writer.PublishAgain(results, report));
        }

        /// <summary>Writes or publishes, then reads the changed tables again to show the new scores.</summary>
        private void Write(ScanResult scan, IOrganizationService service, string message, Func<DescriptionWriter, Action<string>, Func<bool>, IList<ApplyResult>> write)
        {
            var oldScores = ApplyFormatter.GetScores(scan);
            IList<ApplyResult> results = new List<ApplyResult>();
            string scanError = null;

            cancellingMessage = "Cancelling after the current description...";
            SetBusy(true);
            WorkAsync(new WorkAsyncInfo
            {
                Message = message,
                IsCancelable = true,
                Work = (worker, args) =>
                {
                    results = write(new DescriptionWriter(service), text => worker.ReportProgress(0, text), () => worker.CancellationPending);
                    var changedTables = results.Where(r => r.Status == ApplyStatus.Updated).Select(r => r.Change.TableId).Distinct().ToList();
                    if (changedTables.Count == 0) return;

                    try
                    {
                        args.Result = ScanUpdater.Update(scan, changedTables, new DataverseMetadataCollector(service));
                    }
                    catch (Exception ex)
                    {
                        // The descriptions are written: their results matter more than the new scores.
                        scanError = ex.Message;
                    }
                },
                ProgressChanged = args =>
                {
                    if (!isCancelling) SetWorkingMessage(args.UserState as string);
                },
                PostWorkCallBack = args =>
                {
                    SetBusy(false);
                    if (args.Error != null)
                    {
                        LogError("Writing the descriptions failed: {0}", args.Error.GetType().Name);
                        ShowError(args.Error);
                        return;
                    }

                    LogInfo("Descriptions: {0}", ApplyFormatter.FormatStatuses(results));
                    foreach (var result in results.Where(r => r.Message != null)) LogWarning("{0}: {1}", result.Change, result.Message);

                    // Another environment may have been connected in the meantime: show the results, but keep its own data.
                    var updated = (ScanResult)args.Result;
                    if (resultsPanel.Scan == scan)
                    {
                        var publishedTables = results.Where(r => r.Status == ApplyStatus.Updated).Select(r => r.Change.TableName).ToList();
                        var stillWaiting = results.Where(r => r.Status == ApplyStatus.NotPublished).ToList();
                        SetNotPublished(notPublished.Where(r => !publishedTables.Contains(r.Change.TableName) && !stillWaiting.Any(w => w.Change == r.Change)).Concat(stillWaiting).ToList());
                        if (updated != null)
                        {
                            resultsPanel.ShowScan(updated, true);
                            lblStatus.Text = ScoreFormatter.FormatStatus(updated);
                            lblStatus.ToolTipText = lblStatus.Text;
                        }
                    }

                    using (var form = new ApplyResultForm(ApplyFormatter.FormatResults(results, oldScores, updated, scanError))) ShowWindow(form);
                }
            });
        }

        private void SetNotPublished(IList<ApplyResult> results)
        {
            notPublished = results;
            resultsPanel.Fix.CanPublish = results.Count > 0;
        }

        /// <summary>Opens in the Documents folder, like the reports: the file holds descriptions of the environment.</summary>
        internal static SaveFileDialog CreateBackupDialog()
        {
            return new SaveFileDialog
            {
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                FileName = BackupFile.GetName(DateTime.Now),
                DefaultExt = "csv",
                Filter = "CSV file|*.csv"
            };
        }

        private string SaveBackup(IWin32Window owner, IList<DescriptionChange> changes)
        {
            using (var dialog = CreateBackupDialog())
            {
                if (dialog.ShowDialog(owner) != DialogResult.OK) return null;

                try
                {
                    BackupFile.Write(dialog.FileName, changes);
                    LogInfo("Old and new descriptions saved to a file.");
                    return "Saved: " + Path.GetFileName(dialog.FileName);
                }
                catch (Exception ex)
                {
                    LogError("Saving the old and new descriptions failed: {0}", ex.GetType().Name);
                    return "Not saved: " + ex.Message;
                }
            }
        }
    }
}
