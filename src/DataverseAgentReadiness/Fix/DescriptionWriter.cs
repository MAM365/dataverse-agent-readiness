using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using DataverseAgentReadiness.Collectors;
using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;

namespace DataverseAgentReadiness.Fix
{
    /// <summary>
    /// Writes accepted descriptions, then publishes each changed table. The only class of the tool that writes to Dataverse.
    /// Sources: https://learn.microsoft.com/dotnet/api/microsoft.xrm.sdk.messages.updateattributerequest,
    /// https://learn.microsoft.com/dotnet/api/microsoft.xrm.sdk.messages.updateentityrequest
    /// and https://learn.microsoft.com/power-apps/developer/model-driven-apps/publish-customizations
    /// </summary>
    public sealed class DescriptionWriter
    {
        private readonly IOrganizationService service;

        /// <summary>Creates the writer.</summary>
        public DescriptionWriter(IOrganizationService service)
        {
            this.service = service ?? throw new ArgumentNullException(nameof(service));
        }

        /// <summary>Writes the descriptions, one table after the other. A change that fails does not stop the others; an unexpected change does.</summary>
        /// <param name="changes">Changes confirmed by the user.</param>
        /// <param name="solutionUniqueName">Unmanaged solution that receives the changes.</param>
        /// <param name="reportProgress">Called before each step; may be null.</param>
        /// <param name="isCancellationRequested">Polled before each change; may be null. What is already written is still published.</param>
        public IList<ApplyResult> Apply(IEnumerable<DescriptionChange> changes, string solutionUniqueName, Action<string> reportProgress, Func<bool> isCancellationRequested)
        {
            if (changes == null) throw new ArgumentNullException(nameof(changes));
            if (string.IsNullOrWhiteSpace(solutionUniqueName)) throw new ArgumentException("A solution is required.", nameof(solutionUniqueName));

            var results = new List<ApplyResult>();
            string stopReason = null;
            foreach (var table in changes.GroupBy(c => c.TableName).ToList())
            {
                var tableResults = new List<ApplyResult>();
                foreach (var change in table)
                {
                    if (stopReason == null && isCancellationRequested != null && isCancellationRequested()) stopReason = "Cancelled before this description.";
                    if (stopReason != null)
                    {
                        tableResults.Add(new ApplyResult(change, ApplyStatus.NotStarted, stopReason));
                        continue;
                    }

                    reportProgress?.Invoke("Updating " + change + "...");
                    var result = Apply(change, solutionUniqueName);
                    tableResults.Add(result);
                    if (result.Status == ApplyStatus.CheckNeeded) stopReason = "Stopped, because " + result.Change + " needs a check.";
                }

                results.AddRange(tableResults.Any(r => r.Status == ApplyStatus.CheckNeeded) ? tableResults : Publish(table.Key, tableResults, reportProgress));
            }

            return results;
        }

        /// <summary>Publishes again the tables of descriptions that were written but not published.</summary>
        public IList<ApplyResult> PublishAgain(IEnumerable<ApplyResult> results, Action<string> reportProgress)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));

            return results.Where(r => r.Status == ApplyStatus.NotPublished)
                .GroupBy(r => r.Change.TableName)
                .SelectMany(g => Publish(g.Key, g.ToList(), reportProgress))
                .ToList();
        }

        private ApplyResult Apply(DescriptionChange change, string solutionUniqueName)
        {
            MetadataBase component;
            try
            {
                component = Retrieve(change);
            }
            catch (Exception ex)
            {
                return new ApplyResult(change, ApplyStatus.Skipped, "Its latest definition could not be read: " + CleanMessage(ex));
            }

            var reason = GetSkipReason(component, change);
            if (reason != null) return new ApplyResult(change, ApplyStatus.Skipped, reason);

            MetadataSnapshot before;
            IDictionary<int, string> expected;
            try
            {
                before = new MetadataSnapshot(component);
                expected = GetTexts(component);
                expected[change.LanguageCode] = change.NewText;
                SetDescription(component, expected);
                service.Execute(CreateUpdate(component, change, solutionUniqueName));
            }
            catch (Exception ex)
            {
                return new ApplyResult(change, ApplyStatus.Failed, CleanMessage(ex));
            }

            try
            {
                var after = Retrieve(change);
                var differences = before.GetDifferences(new MetadataSnapshot(after));
                var texts = GetTexts(after);
                if (texts.Count != expected.Count || expected.Any(e => !texts.TryGetValue(e.Key, out var text) || text != e.Value))
                    differences = new[] { "Description (not as requested)" }.Concat(differences).ToList();

                return differences.Count == 0
                    ? new ApplyResult(change, ApplyStatus.NotPublished)
                    : new ApplyResult(change, ApplyStatus.CheckNeeded, "Saved, not published. Unexpected difference in: " + string.Join(", ", differences) + ".");
            }
            catch (Exception ex)
            {
                return new ApplyResult(change, ApplyStatus.CheckNeeded, "Saved, not published. The result could not be checked: " + CleanMessage(ex));
            }
        }

        private IList<ApplyResult> Publish(string tableName, IList<ApplyResult> results, Action<string> reportProgress)
        {
            if (results.All(r => r.Status != ApplyStatus.NotPublished)) return results;

            var status = ApplyStatus.Updated;
            string message = null;
            reportProgress?.Invoke("Publishing " + tableName + "...");
            try
            {
                // Schema: https://learn.microsoft.com/power-apps/developer/model-driven-apps/publish-request-schema
                var xml = new XElement("importexportxml", new XElement("entities", new XElement("entity", tableName)));
                service.Execute(new PublishXmlRequest { ParameterXml = xml.ToString(SaveOptions.DisableFormatting) });
            }
            catch (Exception ex)
            {
                status = ApplyStatus.NotPublished;
                message = "Saved, but publishing failed: " + CleanMessage(ex);
            }

            return results.Select(r => r.Status == ApplyStatus.NotPublished ? new ApplyResult(r.Change, status, message) : r).ToList();
        }

        /// <summary>Reads the latest definition, with the changes that are not published yet, so that they are not lost.</summary>
        private MetadataBase Retrieve(DescriptionChange change)
        {
            if (change.ColumnName != null)
            {
                return ((RetrieveAttributeResponse)service.Execute(new RetrieveAttributeRequest
                {
                    EntityLogicalName = change.TableName, LogicalName = change.ColumnName, RetrieveAsIfPublished = true
                })).AttributeMetadata;
            }

            return ((RetrieveEntityResponse)service.Execute(new RetrieveEntityRequest
            {
                LogicalName = change.TableName, EntityFilters = EntityFilters.Entity, RetrieveAsIfPublished = true
            })).EntityMetadata;
        }

        private static string GetSkipReason(MetadataBase component, DescriptionChange change)
        {
            var attribute = component as AttributeMetadata;
            var entity = component as EntityMetadata;
            var blocked = FixItemBuilder.GetBlockedReason(
                (attribute?.IsManaged ?? entity?.IsManaged) != false,
                (attribute?.IsCustomizable ?? entity?.IsCustomizable)?.Value == true);
            if (blocked != null) return "It cannot be updated: " + blocked + ".";

            GetTexts(component).TryGetValue(change.LanguageCode, out var current);
            if ((current ?? string.Empty) == change.OldText) return null;

            return current == change.NewText
                ? "It already has this description, which may not be published yet."
                : "Its description changed since the scan, or has a change that is not published. Scan again and review it.";
        }

        private static OrganizationRequest CreateUpdate(MetadataBase component, DescriptionChange change, string solutionUniqueName)
        {
            if (component is AttributeMetadata attribute)
                return new UpdateAttributeRequest { EntityName = change.TableName, Attribute = attribute, MergeLabels = true, SolutionUniqueName = solutionUniqueName };

            return new UpdateEntityRequest { Entity = (EntityMetadata)component, MergeLabels = true, SolutionUniqueName = solutionUniqueName };
        }

        private static IDictionary<int, string> GetTexts(MetadataBase component)
        {
            return LabelResolver.GetAll((component as AttributeMetadata)?.Description ?? (component as EntityMetadata)?.Description)
                .ToDictionary(t => t.LanguageCode, t => t.Text);
        }

        private static void SetDescription(MetadataBase component, IDictionary<int, string> texts)
        {
            // The other languages are sent unchanged; MergeLabels would keep them in any case.
            var label = new Label();
            foreach (var text in texts) label.LocalizedLabels.Add(new LocalizedLabel(text.Value, text.Key));

            if (component is AttributeMetadata attribute) attribute.Description = label;
            else ((EntityMetadata)component).Description = label;
        }

        /// <summary>Returns an error message without any address: messages are logged and the log must not tell which environment is used.</summary>
        private static string CleanMessage(Exception error) => Regex.Replace(error.Message, @"https?://[^\s'""<>]+", "(address hidden)");
    }
}
