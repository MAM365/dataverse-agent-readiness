using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Tests.Fixtures
{
    /// <summary>
    /// Tables of a real trial environment, rebuilt from the text summary of the tool. Column types are not in that summary:
    /// they are assumptions. Origins are set as the rule engine would.
    /// </summary>
    internal static class SampleTables
    {
        /// <summary>Search status exported from the same environment: account is indexed, the custom tables are not.</summary>
        public static SearchStatusInfo SearchStatus => SearchStatusParser.ParseWebApiResponse(RealSamples.SearchStatusWebApiResponse);

        /// <summary>Badly documented custom table.</summary>
        public static TableInfo Project()
        {
            return new TableInfo
            {
                LogicalName = "mam_prj1",
                SchemaName = "mam_prj1",
                DisplayName = Text("prj1"),
                IsCustom = true,
                IsCustomizable = true,
                ChangeTrackingEnabled = true,
                CanEnableSyncToExternalSearchIndex = true,
                SyncToExternalSearchIndex = false,
                PrimaryNameAttribute = "mam_newcolumn",
                PrimaryIdAttribute = "mam_prj1id",
                Columns =
                {
                    Column("mam_amt_val", "amt_val", ColumnKind.Decimal),
                    Column("mam_iban", "IBAN", ColumnKind.Text),
                    PrimaryName("New column", string.Empty),
                    Column("mam_ref_code", "ref_code", ColumnKind.Text),
                    Column("mam_stat", "Stat", ColumnKind.Choice),
                    SystemColumn("createdon", "Created On", ColumnKind.DateTime)
                },
                QuickFind = new QuickFindInfo
                {
                    Exists = true,
                    ViewName = "Quick Find Active prj1S",
                    FindColumns = { "mam_newcolumn" },
                    ViewColumns = { "mam_newcolumn", "createdon" }
                }
            };
        }

        /// <summary>Custom table whose primary name column has the short description "Contract Title".</summary>
        public static TableInfo ServiceContract()
        {
            return new TableInfo
            {
                LogicalName = "mam_servicecontract",
                SchemaName = "mam_ServiceContract",
                DisplayName = Text("Service Contract"),
                IsCustom = true,
                IsCustomizable = true,
                PrimaryNameAttribute = "mam_newcolumn",
                Columns = { PrimaryName("New column", "Contract Title") }
            };
        }

        /// <summary>Microsoft table with contact details in the search index and in Quick Find.</summary>
        public static TableInfo Account()
        {
            return new TableInfo
            {
                LogicalName = "account",
                SchemaName = "Account",
                DisplayName = Text("Account"),
                IsManaged = true,
                IsCustomizable = true,
                IsValidForAdvancedFind = true,
                IsUserOwned = true,
                Origin = ComponentOrigin.Microsoft,
                CanEnableSyncToExternalSearchIndex = true,
                PrimaryNameAttribute = "name",
                Columns =
                {
                    SystemColumn("name", "Account Name", ColumnKind.Text, "Name"),
                    SystemColumn("emailaddress1", "Email", ColumnKind.Text, "EMailAddress1"),
                    SystemColumn("telephone1", "Main Phone", ColumnKind.Text, "Telephone1"),
                    SystemColumn("telephone2", "Other Phone", ColumnKind.Text, "Telephone2"),
                    SystemColumn("emailaddress2", "Email Address 2", ColumnKind.Text, "EMailAddress2")
                },
                QuickFind = new QuickFindInfo { Exists = true, FindColumns = { "name", "emailaddress1", "telephone1", "telephone2" } }
            };
        }

        /// <summary>Custom, customizable and readable column without description.</summary>
        public static ColumnInfo Column(string name, string displayName, ColumnKind kind)
        {
            return new ColumnInfo
            {
                LogicalName = name.ToLowerInvariant(),
                SchemaName = name,
                DisplayName = Text(displayName),
                Kind = kind,
                IsCustom = true,
                IsCustomizable = true,
                IsValidForRead = true
            };
        }

        /// <summary>Non-custom readable column.</summary>
        public static ColumnInfo SystemColumn(string logicalName, string displayName, ColumnKind kind, string schemaName = null)
        {
            return new ColumnInfo
            {
                LogicalName = logicalName,
                SchemaName = schemaName ?? logicalName,
                DisplayName = Text(displayName),
                Kind = kind,
                IsValidForRead = true,
                Origin = ComponentOrigin.Microsoft
            };
        }

        /// <summary>English label.</summary>
        public static LocalizedText Text(string text) => new LocalizedText(text, 1033);

        private static ColumnInfo PrimaryName(string displayName, string description)
        {
            var column = Column("mam_newcolumn", displayName, ColumnKind.Text);
            column.IsPrimaryName = true;
            column.Description = Text(description);
            return column;
        }
    }
}
