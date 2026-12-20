using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Ui;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Ui
{
    [TestClass]
    public class TableSelectionTests
    {
        private static readonly Guid Samples = Guid.NewGuid();
        private static readonly Guid Other = Guid.NewGuid();

        private readonly TableSummary project = Table("mam_project", "Project", ComponentOrigin.Customer);
        private readonly TableSummary invoice = Table("isv_invoice", "Invoice", ComponentOrigin.Managed);
        private readonly TableSummary account = Table("account", "Account", ComponentOrigin.Microsoft);

        [TestMethod]
        public void TickedSolutions_SelectAllTheirExistingTablesOnce()
        {
            var selection = Create(Samples, Other);

            CollectionAssert.AreEquivalent(new[] { project.MetadataId, invoice.MetadataId, account.MetadataId }, selection.GetSelectedIds().ToArray());
            Assert.AreEqual(1, selection.MissingTableCount);
        }

        [TestMethod]
        public void NoSolution_SelectsNothing()
        {
            Assert.AreEqual(0, Create().GetSelectedIds().Count);
            Assert.AreEqual(0, Create(Guid.NewGuid()).GetSelectedIds().Count);
        }

        [TestMethod]
        public void ExcludingManagedTables_KeepsMicrosoftTables()
        {
            var selection = Create(Samples, Other);
            selection.IncludeManaged = false;

            CollectionAssert.AreEquivalent(new[] { project.MetadataId, account.MetadataId }, selection.GetSelectedIds().ToArray());
            Assert.AreEqual(2, selection.AvailableCount);
            Assert.AreEqual(1, selection.MissingTableCount);
        }

        [TestMethod]
        public void SearchText_FiltersTheListButNotTheSelection()
        {
            var selection = Create(Samples, Other);
            selection.SearchText = " PROJ ";

            Assert.AreEqual("mam_project", selection.GetListed().Single().Single().LogicalName);
            Assert.AreEqual(3, selection.GetSelectedIds().Count);
        }

        [TestMethod]
        public void UntickedTable_StaysUntickedWhenSolutionsChange()
        {
            var selection = Create(Samples);
            selection.SetTicked(new[] { project.MetadataId }, false);
            selection.SetSolutions(new[] { Samples, Other });

            Assert.IsFalse(selection.IsTicked(project.MetadataId));
            Assert.IsFalse(selection.GetSelectedIds().Contains(project.MetadataId));

            selection.SetTicked(new[] { project.MetadataId }, true);
            Assert.IsTrue(selection.GetSelectedIds().Contains(project.MetadataId));
        }

        [TestMethod]
        public void List_IsGroupedByOrigin()
        {
            CollectionAssert.AreEqual(
                new[] { ComponentOrigin.Customer, ComponentOrigin.Managed, ComponentOrigin.Microsoft },
                Create(Samples, Other).GetListed().Select(g => g.Key).ToArray());
        }

        private TableSelection Create(params Guid[] solutionIds)
        {
            var selection = new TableSelection(new ScopeData
            {
                Tables = { project, invoice, account },
                TableIdsBySolution =
                {
                    [Samples] = new HashSet<Guid> { project.MetadataId, account.MetadataId },
                    [Other] = new HashSet<Guid> { account.MetadataId, invoice.MetadataId, Guid.NewGuid() }
                }
            });
            selection.SetSolutions(solutionIds);
            return selection;
        }

        private static TableSummary Table(string logicalName, string displayName, ComponentOrigin origin)
        {
            return new TableSummary { MetadataId = Guid.NewGuid(), LogicalName = logicalName, DisplayName = new LocalizedText(displayName, 1033), Origin = origin };
        }
    }
}
