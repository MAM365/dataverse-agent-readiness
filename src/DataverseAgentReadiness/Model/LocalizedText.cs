namespace DataverseAgentReadiness.Model
{
    /// <summary>
    /// A label value with the language it was read in, so reports can say which language was evaluated.
    /// </summary>
    public sealed class LocalizedText
    {
        /// <summary>An empty label (no text found in any evaluated language).</summary>
        public static readonly LocalizedText Empty = new LocalizedText(string.Empty, 0);

        /// <summary>Creates a label value.</summary>
        /// <param name="text">Label text; null is stored as an empty string.</param>
        /// <param name="languageCode">LCID the text was read in, 0 when unknown or empty.</param>
        public LocalizedText(string text, int languageCode)
        {
            Text = text ?? string.Empty;
            LanguageCode = languageCode;
        }

        /// <summary>Label text, never null.</summary>
        public string Text { get; }

        /// <summary>LCID the text was read in, 0 when empty.</summary>
        public int LanguageCode { get; }

        /// <summary>True when the text is empty or whitespace.</summary>
        public bool IsEmpty => string.IsNullOrWhiteSpace(Text);

        /// <inheritdoc />
        public override string ToString() => Text;
    }
}
