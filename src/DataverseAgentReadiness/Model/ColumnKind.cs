namespace DataverseAgentReadiness.Model
{
    /// <summary>
    /// Data type of a column, simplified from the SDK attribute types for rule evaluation.
    /// </summary>
    public enum ColumnKind
    {
        /// <summary>Any type not listed below.</summary>
        Other = 0,
        /// <summary>Single line of text (String).</summary>
        Text,
        /// <summary>Multiple lines of text (Memo).</summary>
        MultilineText,
        /// <summary>Lookup, Customer or Owner.</summary>
        Lookup,
        /// <summary>Choice (Picklist).</summary>
        Choice,
        /// <summary>Choices (multi-select picklist).</summary>
        MultiChoice,
        /// <summary>Status (statecode).</summary>
        State,
        /// <summary>Status reason (statuscode).</summary>
        Status,
        /// <summary>Yes/No.</summary>
        Boolean,
        /// <summary>Whole number (Integer).</summary>
        WholeNumber,
        /// <summary>Big integer.</summary>
        BigInt,
        /// <summary>Decimal number.</summary>
        Decimal,
        /// <summary>Floating point number (Double).</summary>
        Float,
        /// <summary>Currency (Money).</summary>
        Money,
        /// <summary>Date and time.</summary>
        DateTime,
        /// <summary>Unique identifier.</summary>
        UniqueIdentifier,
        /// <summary>File column.</summary>
        File,
        /// <summary>Image column.</summary>
        Image
    }
}
