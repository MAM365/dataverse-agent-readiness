# Rules

The tool runs 15 rules on the collected metadata. The knowledge rules (K01 to K03) come in a later milestone.

## Where a table comes from
The first match wins. Columns are classified the same way.

| Test | Origin |
|---|---|
| Not a custom table | Microsoft |
| No publisher prefix in its name (e.g. `aaduser`) | Microsoft |
| Prefix of a Microsoft publisher or of the known prefix list | Microsoft |
| Unmanaged | Customer |
| Managed, with a prefix that belongs to no publisher of the environment | Microsoft |
| Any other managed table | Managed: from an ISV, or your own solution deployed as managed |

Microsoft documents no official list of its prefixes. The known list is `adx`, `bot`, `msa`, `msdyn`, `msdynce`, `msdynmkt`, `msfp`, `mspcat`, `mspp`, `sa`. A publisher is also treated as Microsoft when its name starts with "Microsoft".

## Which Microsoft tables get T05 and T07
Only the tables business users work with, such as `account`, `contact` or `task`. All of these must be true:

- `IsCustomEntity` is false
- `IsValidForAdvancedFind` is true
- `IsCustomizable` is true
- `CanEnableSyncToExternalSearchIndex` is true
- `OwnershipType` is `UserOwned`
- `IsIntersect` is false

Source: [EntityMetadata reference](https://learn.microsoft.com/power-apps/developer/data-platform/webapi/reference/entitymetadata).

The `AlwaysIncludedMicrosoftTables` setting lists the logical names of Microsoft tables that always get T05 and T07, even if they fail these tests. It is empty by default. T05 is still skipped for a table that can never be indexed.

## Table rules

| ID | Reported when | Severity | User-facing Microsoft tables |
|---|---|---|---|
| T01 | The description is empty | High | No |
| T02 | The description has fewer than 30 characters or repeats the display name | Medium | No |
| T03 | The display name is the schema name, contains an underscore, is one word followed by a number ("prj1"), or is a placeholder ("New table") | Medium | No |
| T04 | Change tracking is disabled | High | No |
| T05 | Dataverse search is provisioned but does not index the table. Skipped when T06 applies | Medium | Yes |
| T06 | The table can never be indexed | Info | No |
| T07 | Quick Find searches no column other than the primary name. Skipped when there is no readable Quick Find view | Medium | Yes |
| T08 | Quick Find has Find columns that Dataverse search ignores. Currency columns are accepted | Low | No |
| T09 | Dataverse search is not provisioned (reported once per environment) | High | - |

## Column rules
C01 to C05 check columns that do not come from Microsoft, including those added to Microsoft tables such as `account`. They skip helper columns, the primary key, audit columns and base currency columns.

| ID | Reported when | Severity |
|---|---|---|
| C01 | The description is empty | Medium |
| C02 | The description has fewer than 20 characters or repeats the display name | Low |
| C03 | The display name looks technical or is a placeholder (same checks as T03) | Medium |
| C04 | A numeric column, or a text column named like a code, has no description. Reported in addition to C01 | High |
| C05 | A choice column has options without a description | Low |
| C06 | A potentially sensitive column is in the search index, or in the Quick Find view that feeds it. Checks every readable column, on every table. The Quick Find view is ignored when the table can never be indexed | High |

## Known limits
**Microsoft tables (T05 and T07)**
- The tests above were tuned on an environment without Sales or Service apps. They must be validated again on a Sales or Service environment before v1.0.
- `msdyn_` tables (and other custom Microsoft tables) and organization-owned tables never get T05 or T07 unless they are in `AlwaysIncludedMicrosoftTables`.

**Sensitive columns (C06)**
- A column is potentially sensitive when column security is enabled or when its schema or display name contains a sensitive word. It can miss columns and report harmless ones.
- The words are in English: email, phone, mobile, birth, ssn, nationalid, passport, iban, bic, salary, password, token, secret, health, religion. Words of 4 letters or fewer must match a whole word.
- Filter columns of the Quick Find view also feed the index, but the tool does not read them. They are reported once the table is indexed.

## Not evaluated
A rule that cannot be evaluated, or that fails, is listed under "Not evaluated" with the reason. The other rules continue.

The thresholds and lists have default values in `RuleSettings`. They will become editable in the tool with the settings milestone (M5).
