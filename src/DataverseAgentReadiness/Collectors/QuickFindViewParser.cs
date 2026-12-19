using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Collectors
{
    /// <summary>
    /// Extracts Find and View columns from a Quick Find view (<c>savedquery</c> with <c>querytype</c> = 4). Pure.
    /// </summary>
    /// <remarks>
    /// Find columns are the conditions of the <c>filter</c> marked <c>isquickfindfields="1"</c>
    /// (https://learn.microsoft.com/power-apps/developer/data-platform/quick-find). If no filter carries that flag,
    /// conditions whose value is the <c>{0}</c> search placeholder are used instead.
    /// View columns are the <c>cell</c> names of <c>layoutxml</c>
    /// (https://learn.microsoft.com/power-apps/developer/model-driven-apps/customize-entity-views).
    /// Columns of related tables are kept apart: Dataverse search ignores them
    /// (https://learn.microsoft.com/power-platform/admin/configure-relevance-search-organization).
    /// </remarks>
    public static class QuickFindViewParser
    {
        private const string SearchPlaceholder = "{0}";

        /// <summary>Parses a Quick Find view.</summary>
        /// <param name="viewName">View name, copied to the result.</param>
        /// <param name="fetchXml">Value of <c>savedquery.fetchxml</c>.</param>
        /// <param name="layoutXml">Value of <c>savedquery.layoutxml</c>; may be empty.</param>
        /// <returns>The parsed view; <see cref="QuickFindInfo.Error"/> is set when the XML is invalid.</returns>
        public static QuickFindInfo Parse(string viewName, string fetchXml, string layoutXml)
        {
            var result = new QuickFindInfo { Exists = true, ViewName = viewName };

            try
            {
                ParseFetchXml(fetchXml, result);
                ParseLayoutXml(layoutXml, result);
            }
            catch (XmlException ex)
            {
                result.Error = "Quick Find view XML could not be parsed: " + ex.Message;
            }

            return result;
        }

        private static void ParseFetchXml(string fetchXml, QuickFindInfo result)
        {
            if (string.IsNullOrWhiteSpace(fetchXml))
            {
                result.Error = "Quick Find view has no FetchXML.";
                return;
            }

            var entity = XDocument.Parse(fetchXml).Root?.Element("entity");
            if (entity == null)
            {
                result.Error = "Quick Find view FetchXML has no <entity> element.";
                return;
            }

            var quickFindFilters = entity.Descendants("filter")
                .Where(f => (string)f.Attribute("isquickfindfields") == "1")
                .ToList();

            var conditions = quickFindFilters.Any()
                ? quickFindFilters.SelectMany(f => f.Descendants("condition"))
                : entity.Descendants("condition").Where(c => (string)c.Attribute("value") == SearchPlaceholder);

            foreach (var condition in conditions.Distinct())
            {
                var attribute = (string)condition.Attribute("attribute");
                if (string.IsNullOrEmpty(attribute)) continue;

                var relatedAlias = RelatedAlias(condition);
                if (relatedAlias == null)
                    AddDistinct(result.FindColumns, attribute);
                else
                    AddDistinct(result.RelatedFindColumns, relatedAlias + "." + attribute);
            }
        }

        private static void ParseLayoutXml(string layoutXml, QuickFindInfo result)
        {
            if (string.IsNullOrWhiteSpace(layoutXml)) return;

            foreach (var cell in XDocument.Parse(layoutXml).Descendants("cell"))
            {
                var name = (string)cell.Attribute("name");
                if (string.IsNullOrEmpty(name)) continue;

                if (name.IndexOf('.') >= 0)
                    AddDistinct(result.RelatedViewColumns, name);
                else
                    AddDistinct(result.ViewColumns, name);
            }
        }

        /// <summary>
        /// Returns the related-table alias of a condition (its <c>entityname</c> attribute, or the enclosing
        /// <c>link-entity</c> alias/name), or null when the condition is on the main table.
        /// </summary>
        private static string RelatedAlias(XElement condition)
        {
            var entityName = (string)condition.Attribute("entityname");
            if (!string.IsNullOrEmpty(entityName)) return entityName;

            var linkEntity = condition.Ancestors("link-entity").FirstOrDefault();
            if (linkEntity == null) return null;

            return (string)linkEntity.Attribute("alias") ?? (string)linkEntity.Attribute("name");
        }

        private static void AddDistinct(IList<string> list, string value)
        {
            if (!list.Contains(value, StringComparer.OrdinalIgnoreCase)) list.Add(value);
        }
    }
}
