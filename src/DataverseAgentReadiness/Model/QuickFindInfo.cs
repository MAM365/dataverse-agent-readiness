using System.Collections.Generic;

namespace DataverseAgentReadiness.Model
{
    /// <summary>
    /// Columns of a table's Quick Find view. The Find, View and Filter columns of this view drive the Dataverse search index.
    /// </summary>
    public sealed class QuickFindInfo
    {
        /// <summary>True when a Quick Find view was found for the table.</summary>
        public bool Exists { get; set; }

        /// <summary>Name of the view.</summary>
        public string ViewName { get; set; }

        /// <summary>Find columns of the table itself (logical names).</summary>
        public IList<string> FindColumns { get; set; } = new List<string>();

        /// <summary>Find columns on related tables (<c>alias.column</c>); Dataverse search ignores them.</summary>
        public IList<string> RelatedFindColumns { get; set; } = new List<string>();

        /// <summary>View columns of the table itself (logical names).</summary>
        public IList<string> ViewColumns { get; set; } = new List<string>();

        /// <summary>View columns on related tables (<c>alias.column</c>); Dataverse search ignores them.</summary>
        public IList<string> RelatedViewColumns { get; set; } = new List<string>();

        /// <summary>Why the view could not be read, or null when parsing succeeded.</summary>
        public string Error { get; set; }
    }
}
