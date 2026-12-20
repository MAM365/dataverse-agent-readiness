using System.Collections.Generic;
using DataverseAgentReadiness.Fix;

namespace DataverseAgentReadiness.Ai
{
    /// <summary>One call to the AI provider: some descriptions of one table.</summary>
    public sealed class DescriptionRequest
    {
        /// <summary>Logical name of the table.</summary>
        public string TableLogicalName { get; set; }

        /// <summary>Descriptions asked for.</summary>
        public IList<FixItem> Items { get; set; } = new List<FixItem>();

        /// <summary>Exact body sent to the provider.</summary>
        public string Body { get; set; }
    }
}
