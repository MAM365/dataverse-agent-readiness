namespace DataverseAgentReadiness.Model
{
    /// <summary>One option of a choice, status or yes/no column.</summary>
    public sealed class ChoiceOptionInfo
    {
        /// <summary>Option value (for yes/no: 1 = true, 0 = false).</summary>
        public int Value { get; set; }

        /// <summary>Option label.</summary>
        public LocalizedText Label { get; set; } = LocalizedText.Empty;

        /// <summary>Option description.</summary>
        public LocalizedText Description { get; set; } = LocalizedText.Empty;
    }
}
