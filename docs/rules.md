# Rules

The tool runs 15 rules on the collected metadata. The knowledge rules (K01 to K03) come in a later milestone.

## Where a table comes from
The first match wins. Columns are classified the same way.

| Test | Origin |
|---|---|
| Not a custom table | Microsoft |
| Custom and unmanaged | Customer |
| Managed, without a publisher prefix in its name (e.g. `aaduser`) | Microsoft |
| Managed, with the prefix of a Microsoft publisher or of the known prefix list | Microsoft |
| Any other managed table | Managed: from an ISV, or your own solution deployed as managed |

Microsoft documents no official list of its prefixes. The known list is `adx`, `msa`, `msdyn`, `msdynce`, `msdynmkt`, `msfp`, `mspcat`, `mspp`. A publisher is also treated as Microsoft when its name starts with "Microsoft".

## Table rules

| ID | Reported when | Severity | Microsoft tables |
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
| C06 | A potentially sensitive column is in the search index, or in the Quick Find view that feeds it. Checks every readable column, on every table | High |

## Limits of C06
- A column is potentially sensitive when column security is enabled or when its schema or display name contains a sensitive word. It can miss columns and report harmless ones.
- The words are in English: email, phone, mobile, birth, ssn, nationalid, passport, iban, bic, salary, password, token, secret, health, religion. Words of 4 letters or fewer must match a whole word.
- Filter columns of the Quick Find view also feed the index, but the tool does not read them. They are reported once the table is indexed.

## Not evaluated
A rule that cannot be evaluated, or that fails, is listed under "Not evaluated" with the reason. The other rules continue.

The thresholds and word lists will become configurable in the settings.
