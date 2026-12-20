using System.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>C04: a numeric or code-like column has no description, so its unit or meaning is unknown. Reported in addition to C01.</summary>
    public sealed class C04AmbiguousValueWithoutDescription : ColumnRule
    {
        /// <inheritdoc />
        public override string Id => "C04";

        /// <inheritdoc />
        public override Severity Severity => Severity.High;

        private static readonly ColumnKind[] NumericKinds =
        {
            ColumnKind.WholeNumber, ColumnKind.BigInt, ColumnKind.Decimal, ColumnKind.Float, ColumnKind.Money
        };

        /// <summary>True for a numeric column, or a text column named like a code, whether it has a description or not.</summary>
        public static bool IsAmbiguous(ColumnInfo column, RuleSettings settings)
        {
            return NumericKinds.Contains(column.Kind) || IsCodeLike(column, settings);
        }

        private static bool IsCodeLike(ColumnInfo column, RuleSettings settings)
        {
            return column.Kind == ColumnKind.Text && NameMatcher.FindWholeWord(column, settings.CodeWords) != null;
        }

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, ColumnInfo column, RuleContext context)
        {
            if (!column.Description.IsEmpty) return null;

            if (NumericKinds.Contains(column.Kind))
                return CreateFinding(table, column, "This numeric column has no description, so its unit and meaning are unknown.", "Describe the value and its unit.", Fixability.Ai);

            if (IsCodeLike(column, context.Settings))
                return CreateFinding(table, column, "This column looks like a code or reference but has no description.", "Describe the format of the code and where it comes from.", Fixability.Ai);

            return null;
        }
    }
}
