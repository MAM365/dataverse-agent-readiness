using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;
using Microsoft.Xrm.Sdk;

namespace DataverseAgentReadiness.Collectors
{
    /// <summary>
    /// Reads an SDK label: the user's localized label first, then the label in the organization base language.
    /// </summary>
    public static class LabelResolver
    {
        /// <summary>Resolves a label to a text and the language it was read in.</summary>
        /// <param name="label">SDK label, may be null.</param>
        /// <param name="baseLanguageCode">Organization base language LCID.</param>
        /// <returns>The resolved text, or <see cref="LocalizedText.Empty"/>.</returns>
        public static LocalizedText Resolve(Label label, int baseLanguageCode)
        {
            if (label == null)
            {
                return LocalizedText.Empty;
            }

            var user = label.UserLocalizedLabel;
            if (user != null && !string.IsNullOrWhiteSpace(user.Label))
            {
                return new LocalizedText(user.Label, user.LanguageCode);
            }

            var baseLabel = label.LocalizedLabels?
                .FirstOrDefault(l => l.LanguageCode == baseLanguageCode && !string.IsNullOrWhiteSpace(l.Label));

            return baseLabel == null
                ? LocalizedText.Empty
                : new LocalizedText(baseLabel.Label, baseLabel.LanguageCode);
        }

        /// <summary>Returns the texts of a label in every language that has one.</summary>
        public static IList<LocalizedText> GetAll(Label label)
        {
            return (label?.LocalizedLabels ?? Enumerable.Empty<LocalizedLabel>())
                .Where(l => !string.IsNullOrWhiteSpace(l.Label))
                .Select(l => new LocalizedText(l.Label, l.LanguageCode))
                .ToList();
        }
    }
}
