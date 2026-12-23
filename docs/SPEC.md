# Dataverse Agent Readiness - Functional & Technical Specification

| Item | Value |
|---|---|
| Product | Dataverse Agent Readiness (XrmToolBox tool) |
| Version of this spec | 1.0 - 2026-12-05 |
| Owner | Mustapha Amrani (mustaphaamrani.com) |
| License | MIT, open source on GitHub |
| Target release | v1.0 public in the XrmToolBox Tool Library |

Legend used in this document: **[VERIFIED]** = checked against Microsoft / XrmToolBox documentation on 2026-12-05. **[TO VERIFY]** = the implementer must confirm against the official reference before coding. Never invent an API, property or message name.

---

## 1. Problem statement

Copilot Studio agents, Microsoft 365 Copilot and other AI agents increasingly answer questions over Dataverse data. Their answer quality depends heavily on metadata quality:

- Microsoft documents that **descriptions, synonyms and glossary terms** improve generated responses when Dataverse tables are used as a knowledge source, and gives the example of a cryptic column `cr_123_abc` that needs a description to be understood. [VERIFIED - learn.microsoft.com/microsoft-copilot-studio/knowledge-add-dataverse]
- Dataverse knowledge relies on **Dataverse search**, whose index is driven by each table's **Quick Find view** and table settings. [VERIFIED - learn.microsoft.com/power-platform/admin/configure-relevance-search-organization]

In real projects, most custom tables and columns have no description, display names mirror schema names, choice values are undocumented, and sensitive columns are sometimes indexed for search without anyone noticing.

## 2. Goal

Give makers, functional consultants and architects a **score per table and per environment** that answers: *"Is this Dataverse data understandable and safely usable by an AI agent?"*, with **actionable findings** and an **assisted fix** (AI-generated descriptions reviewed by a human, written back to an unmanaged solution).

## 3. Target users

| Persona | Need |
|---|---|
| Functional consultant / maker | Know which tables to improve before adding them as agent knowledge |
| Solution architect | Environment-wide readiness report for a design review or a go-live gate |
| Governance / CoE lead | Detect sensitive columns exposed to search, track progress over time |
| Copilot Studio agent builder | Check that knowledge-source tables are well described, with synonyms and glossary terms where available |

## 4. Scope

### 4.1 In scope v1.0
1. Connect via the standard XrmToolBox connection.
2. Select scope: one or more solutions, or a manual table selection. Default: every table of the ticked solutions, including Microsoft tables, so that sensitive columns on tables such as `account` are not missed.
3. Scan table, column and choice metadata, Quick Find view, Dataverse search status, and Copilot knowledge configuration (when the tables exist).
4. Compute scores (table, solution, environment) and list findings with severity and remediation text.
5. Export report: self-contained HTML, CSV and JSON.
6. Assisted fix: generate table and column descriptions with an LLM (user-provided endpoint and key), review in a grid, write accepted values to Dataverse inside a chosen unmanaged solution, then publish.

### 4.2 Out of scope v1.0 (backlog)
- Creating/updating synonyms and glossary terms (read-only in v1.0; write in v1.2).
- Modifying Quick Find views or table settings (we only recommend).
- Analysing record data quality (empty values, duplicates).
- Multi-environment comparison and trend history (v1.3).
- CLI / pipeline mode (v2).

## 5. Functional requirements

### 5.1 Main screen layout
- **Toolbar**: Load solutions · Scan · Cancel · Export · Settings · Help (link to blog article). Generating and applying descriptions start from the Fix tab.
- **Left panel**: scope selector (solutions list with checkboxes, then tables tree with checkboxes and search box). Options: include system (non-custom) columns yes/no (default no), include managed tables yes/no (default yes for scan, writes always blocked on non-customizable items).
- **Center grid "Tables"**: Table display name, logical name, score (0-100 with color band), # findings High/Medium/Low, Dataverse search status, used as agent knowledge yes/no.
- **Bottom/right grid "Findings"** for the selected table: Rule ID, Severity, Object (table/column/option), Message, Remediation, Fixable (yes/no).
- **Tab "Fix"**: review grid for AI suggestions (see 5.5).
- Above the grids: environment score, sensitive column counters (see 5.4) and environment findings (T09).
- Status bar: environment name, scan duration, environment score (marked as partial when the scan was cancelled), sensitive column counters.

All Dataverse calls run asynchronously using XrmToolBox `WorkAsync` so the UI never freezes; long scans show progress per table and can be cancelled.

### 5.2 Data collected (read-only)

| Data | API | Status |
|---|---|---|
| Solutions and their components | Query `solution` and `solutioncomponent` (componenttype 1 = Entity, 2 = Attribute) | [TO VERIFY component type codes] |
| Publishers | Query `publisher` (`uniquename`, `friendlyname`, `customizationprefix`), used to recognise Microsoft components | [VERIFIED - learn.microsoft.com/power-apps/developer/data-platform/reference/entities/publisher] |
| Table metadata | `RetrieveEntityRequest` with `EntityFilters.Entity | EntityFilters.Attributes` per selected table (avoid `RetrieveAllEntities` with attributes: too heavy) | [VERIFIED standard SDK] |
| Table properties | `EntityMetadata.Description`, `DisplayName`, `SchemaName`, `IsCustomEntity`, `IsManaged`, `IsCustomizable`, `ChangeTrackingEnabled`, `CanEnableSyncToExternalSearchIndex` | [TO VERIFY exact property names on EntityMetadata] |
| Column properties | `AttributeMetadata.Description`, `DisplayName`, `SchemaName`, `AttributeType`, `IsCustomAttribute`, `IsManaged`, `IsCustomizable`, `IsSecured`, `IsValidForRead`, `AttributeOf` (skip virtual/child columns) | [VERIFIED standard SDK] |
| Choice values | `PicklistAttributeMetadata.OptionSet.Options[].Label / Description`, same for `MultiSelectPicklist`, `State`, `Status`, `Boolean` | [VERIFIED standard SDK] |
| Quick Find view | `savedquery` where `returnedtypecode = <table>` and `querytype = 4`; parse `fetchxml` (filter conditions with `value="{0}"` = Find columns) and `layoutxml` (View columns) | [TO VERIFY parsing rules on a real org] |
| Dataverse search status | Web API function `searchstatus` (GET, no parameters), called through `CrmServiceClient.ExecuteCrmWebRequest` ([Learn](https://learn.microsoft.com/dotnet/api/microsoft.xrm.tooling.connector.crmserviceclient.executecrmwebrequest)) because the SDK message failed on a real environment ("Expected non-empty Guid."). Only OAuth, client secret and certificate connections are supported; other types are reported as "Not evaluated". The `response` property is a JSON string containing: `value.status` (notprovisioned / provisioninginprogress / provisioned), `value.entitystatusresults[]` with `entitylogicalname`, `entitystatus`, `searchableindexedfieldinfomap` | [VERIFIED - learn.microsoft.com/power-apps/developer/data-platform/search/statistics-status] |
| Search index size | SDK message `searchstatistics` (`storagesizeinbytes`, `documentcount`) - informational only | [VERIFIED] |
| Agent knowledge sources | Active records of table `dvtablesearch` (`name`, `searchtype`) and child `dvtablesearchentity` (`entitylogicalname` = table logical name, lookup `dvtablesearch`) | [VERIFIED - learn.microsoft.com/power-apps/developer/data-platform/reference/entities/dvtablesearchentity] |
| Agents using a source, name and description of the source | Active `botcomponent` records with `componenttype` 16 (Knowledge Source) and an agent (`parentbotid`), linked by the N:N `botcomponent_dvtablesearch`. The description typed in Copilot Studio is `botcomponent.description`; `dvtablesearch.description` stays empty | [VERIFIED - learn.microsoft.com/power-apps/developer/data-platform/reference/entities/botcomponent, and on a test environment] |
| Synonyms | Table `copilotsynonyms`: `columnlogicalname`, `synonyms`, `description`, lookup `skillentity` -> `dvtablesearchentity` | [VERIFIED] |
| Glossary | Table `copilotglossaryterm`: `term`, `description`, lookup `skill` -> `dvtablesearch` | [VERIFIED] |

If a Copilot table (`dvtablesearch`, `botcomponent`, `copilotsynonyms`, `copilotglossaryterm`) does not exist or is not readable in the environment, the K-rules that need it are marked "Not evaluated" and, when the sources themselves cannot be read, the knowledge sub-score is excluded (weights redistributed). Never fail the scan for that reason.

Language handling: read `Label.UserLocalizedLabel` first, then the `LocalizedLabels` entry matching the organization base language (`organization.languagecode`). Report which language was evaluated.

### 5.3 Rules catalog v1.0

Severity points: High = 10, Medium = 5, Low = 2, Info = 0.
"In-scope column" = column that does not come from Microsoft (or all columns if "include system columns" is ticked), valid for read, not a child/virtual helper column (`AttributeOf` empty), not the primary key, excluding `*_base` money columns and system audit columns (createdon, modifiedby, versionnumber, etc.).

**Origin of tables and columns.** Many Microsoft tables are reported as custom and managed, so each table and column is classified; the first match wins:
1. Not custom: **Microsoft**.
2. No publisher prefix in its name (e.g. `aaduser`): **Microsoft**.
3. Prefix of a Microsoft publisher or of the configurable prefix list: **Microsoft**.
4. Unmanaged: **Customer**.
5. Managed, with a prefix that belongs to no publisher of the environment: **Microsoft**.
6. Other managed: **Managed** (ISV, or the customer's own solution deployed as managed).

All rules apply to Customer and Managed tables. On Microsoft tables, C06 applies to every readable column and C01-C05 to columns that do not come from Microsoft. T05 and T07 apply only to user-facing Microsoft tables: not custom, shown in Advanced Find, customizable, can be indexed, user-owned and not an intersect table. This choice was not verified on a Sales or Service environment (known limit of v1.0). A configurable list (empty by default) adds Microsoft tables that always get T05 and T07. AI fixes are offered only on unmanaged, customizable components.

**Table rules**

| ID | Rule | Severity | Fixable |
|---|---|---|---|
| T01 | Table description is empty | High | AI |
| T02 | Table description shorter than 30 characters or equal to the display name | Medium | AI |
| T03 | Table display name looks technical (equals schema name, contains an underscore, or is a single word followed by a number such as "prj1") or is a default placeholder such as "New table" (configurable list) | Medium | Manual |
| T04 | Change tracking disabled (required for Dataverse search). Skipped when T06 applies | High | Manual |
| T05 | Table not indexed by Dataverse search (absent from `searchstatus` results) while Dataverse search is provisioned. Skipped when T06 applies; "Not evaluated" when search is not provisioned or its status is unknown | Medium | Manual |
| T06 | `CanEnableSyncToExternalSearchIndex` = false (table can never be indexed) | Info | - |
| T07 | Quick Find view has no Find column other than the primary name | Medium | Manual |
| T08 | Quick Find Find columns include unsupported types (only text, multiline text, lookup and choice, including status and status reason, are searchable; others are ignored). Currency columns are not reported because Microsoft recommends adding them | Low | Manual |
| T09 | Dataverse search not provisioned in the environment (environment-level finding, reported once) | High | Manual |

**Column rules**

| ID | Rule | Severity | Fixable |
|---|---|---|---|
| C01 | Column description empty | Medium (High if the table is used as agent knowledge) | AI |
| C02 | Column description shorter than 20 characters or equal to its display name | Low | AI |
| C03 | Column display name looks technical or is a default placeholder such as "New column" (same heuristics as T03) | Medium | Manual |
| C04 | Numeric, decimal, money or code-like text column (name contains the whole word code, id, num, number, ref or reference) without description | High | AI |
| C05 | Choice column: one or more options have an empty description | Low | AI (v1.1) |
| C06 | Potentially sensitive column indexed by Dataverse search, checked on every readable column including system columns: `IsSecured` = true OR name matches the sensitive dictionary (email, phone, mobile, birth, ssn, nationalid, passport, iban, bic, salary, password, token, secret, health, religion...) AND present in `searchableindexedfieldinfomap` or Quick Find columns; the message tells the two cases apart. Quick Find columns are ignored when the table can never be indexed. Names are the schema and display names; words of 4 letters or fewer must match a whole word | High (governance) | Manual |

**Knowledge rules** (only for knowledge sources and tables referenced by an active `dvtablesearch` record and included in the scan). K01 and K03 are reported once per source, and shown under each of its tables. A source counts only when an agent uses it. Microsoft creates sources that no agent uses: they are ignored by the rules and the score, and listed in the Details tab.

| ID | Rule | Severity | Fixable |
|---|---|---|---|
| K01 | In at least one agent, the knowledge source has an empty or short (<50 chars) description, or the default one generated by Copilot Studio (starts with "This knowledge source answers questions found in the following Dataverse items:", case-insensitive; configurable list) | Medium | Manual (v1.2: AI) |
| K02 | Table used as knowledge has in-scope columns without synonyms in any of its sources (one finding per table) | Info | Manual (v1.2: write) |
| K03 | Knowledge source has zero glossary terms (`copilotglossaryterm`) | Info | Manual (v1.2: write) |

K02 and K03 are for information and never change the score. In the new agents experience, Dataverse sources have no synonyms or glossary and rely on table and column descriptions ([Learn](https://learn.microsoft.com/microsoft-copilot-studio/agents-experience/knowledge-add-dataverse-tables#known-limitations)). Microsoft documents no field that tells which experience a source comes from, so the messages say that synonyms and glossary terms are optional and not always available.

The sensitive-name dictionary and all thresholds must be configurable in Settings (XML file in the XrmToolBox settings folder, see 5.7) and documented in the README.

### 5.4 Scoring model

Per table, each sub-score is 0-100, then weighted:

| Sub-score | Weight | Computation |
|---|---|---|
| Description coverage | 40 | % of in-scope columns passing C01/C02/C04, with C04 columns counting double |
| Table description | 10 | 100 if T01 and T02 pass, 50 if only T02 fails, 0 otherwise |
| Naming quality | 15 | % of table + in-scope columns passing T03/C03 |
| Search readiness | 20 | % of T04, T05, T07 and T08 passing (25 points each when all four are evaluated). 0 when T09 fails. A table that can never be indexed (T06) fails T05, and fails T04 when its change tracking is disabled, although neither is listed |
| Knowledge enrichment | 15 | Only if the table is used as knowledge: 100 when all its sources pass K01, 0 otherwise. K02 and K03 do not count. If the table is not used as knowledge, excluded and weights renormalised |

**What is left out.** A check that was not evaluated, or that does not apply to the table, counts neither as passed nor as failed. A sub-score without any evaluated check is excluded and the weights are renormalised.

**Microsoft tables.** A Microsoft table is scored only when it has in-scope columns, and only with the rules that apply to it. The others show "Not scored"; their findings stay visible.

Governance cap: if any C06 finding exists, the table score is capped at 60 and flagged with a shield icon, whatever the other sub-scores.

Search cap: if Dataverse search is not provisioned (T09 fails), or is provisioned but does not index the table (T05 fails, or T06 applies), the table score is capped at 74, so the table cannot be "Agent ready": Copilot Studio Dataverse knowledge requires Dataverse search ([Learn](https://learn.microsoft.com/microsoft-copilot-studio/knowledge-add-dataverse)). If both caps apply, the lowest wins. The table detail shows the reason of the cap.

**Sensitive column counters.** They count the C06 findings on all tables, scored or not, and do not change the score:
- "Potentially sensitive columns exposed to search: N": on tables indexed by Dataverse search.
- "Potentially sensitive columns in Quick Find on non-indexed tables: N": on the other tables. Their columns would be indexed if the table was enabled for search.

When the search status is unknown, the tool cannot tell them apart and shows one total instead. The counters are shown above the grids and in the status bar, and included in every export.

Bands: 0-49 red "Not ready", 50-74 orange "Partially ready", 75-100 green "Agent ready".
Solution / environment score = average of table scores weighted by number of in-scope columns. A table without in-scope columns has no weight.

### 5.5 Assisted fix (AI generation)

Scope: descriptions of tables and columns reported by T01, T02, C01, C02 or C04. Only **unmanaged and customizable** components can be updated. The others are listed as "Cannot update" with the reason, and are never sent to be described or written.

1. The **Fix** tab lists each description once for the chosen language: empty ones first, then existing ones ("Replaces existing text"), then those that cannot be updated. Nothing is ticked at first. **Select all empty** never selects an existing description. The language is the base language of the environment by default; the user can choose another enabled language (`RetrieveProvisionedLanguagesRequest`).
2. Settings, tab **AI**: provider (Azure OpenAI, OpenAI, or OpenAI-compatible with a custom base URL), address, deployment or model name, API key, maximum tokens per answer. Azure OpenAI: only `https` addresses ending with `.openai.azure.com` or `.services.ai.azure.com` are accepted. OpenAI: the address is fixed. OpenAI-compatible: any `https` base address without user name, parameter or fragment; `/chat/completions` is added to it. A button fills in the address of Google Gemini (`https://generativelanguage.googleapis.com/v1beta/openai/`). The model name is free text with no default, because model names change often. The tab warns about free tiers. The key is encrypted with Windows DPAPI (`ProtectedData`, CurrentUser scope), never shown again, exported or logged. A saved key is never sent to another address.
3. One request per table, at most 40 columns to describe per request. It contains the logical and display names, the type, lookup targets, choice labels and existing descriptions. The other unmanaged columns of a table are added as context when the table itself is described. The names and description of the table are sent with its columns, even when the table itself cannot be updated. **Record data is never sent, and there is no option to send it.** The environment, agents and users are never sent.
4. The exact requests are shown before the first call to a provider and model in a session, and at any time with **Preview request**.
5. Chat Completions API with a strict JSON schema, through `HttpClient`, without redirection. The key is sent in the `api-key` header to Azure OpenAI, and as `Authorization: Bearer` to the others. A compatible provider gets only `model`, `messages`, `max_completion_tokens` and `response_format`; it must support all four. An unusable or incomplete answer is asked again once, then reported. A failed table does not stop the others; a refused key does. Descriptions: 1-2 sentences, at most 250 characters (longer ones are marked), business language, no invented business rules.
6. Review: current and suggested text side by side, suggestion editable, **Accept** tick box off by default. **Accept all new** never accepts a suggestion that replaces a text.
7. **Apply accepted** opens a confirmation: environment, counts, old and new texts, tables to publish, and the target **unmanaged solution**. The Default solution is not offered; the scanned solution is proposed when it is the only unmanaged one. Tables that are not in the solution are named. **Cancel** is the default button. The user can save the old and new texts to `AgentReadiness_backup_<date>.csv`, in the Documents folder by default; the file name never has the environment. There is no automatic undo.
8. For each accepted item, the tool reads the latest definition, including unpublished changes (`RetrieveAsIfPublished = true`). It skips the item if it cannot be read, is managed or not customizable, or if its description is not the one reviewed. It changes only the description label, and sends `UpdateEntityRequest` / `UpdateAttributeRequest` with `MergeLabels = true` and `SolutionUniqueName`. It then reads the definition again: if anything else changed, it does not publish that table and stops. [VERIFIED on the test environment on 2026-12-20: no other property changed, and nothing was added to a solution that already contained the table]
9. One `PublishXmlRequest` per changed table, never `PublishAllXmlRequest`. A failed publication does not stop the other tables and can be sent again with **Publish again**. **Cancel** stops before the next description; what is already saved is still published.
10. The result lists what was updated, skipped or refused, with the reason. The changed tables are read again, with the same settings, to show the scores before and after. Addresses are removed from the error messages of this step; the AI key is never in them.

### 5.6 Exports
- **HTML**: single self-contained file (inline CSS, no external calls), header with environment name/URL, date, tool version, environment score, sensitive column counters (see 5.4), scores per table with the reason of a cap, findings table filterable by severity (vanilla JS), items not evaluated, "Generated with Dataverse Agent Readiness - mustaphaamrani.com" footer link. Every value is HTML-encoded.
- **CSV**: one row per finding (Environment, Table, Object, Column, RuleId, Severity, Message, Remediation, Fixability, SensitiveColumnsExposedToSearch, SensitiveColumnsOnNonIndexedTables). The two counters are repeated on every row, so the file stays a plain table for Excel and Power BI; they are empty when the search status is unknown. Column is the logical name, empty for a table, source or environment finding. A knowledge source finding is one row that lists the scanned tables of the source. UTF-8 with byte order mark, comma as separator; a cell that Excel could run as a formula starts with an apostrophe.
- **JSON**: full scan result (including the sensitive column counters and the settings used, stable schema separate from the internal classes, versioned `schemaVersion: "1.0"`) to enable future CLI/pipeline and trend features. K01, K02 and K03 findings have the id of their knowledge source; it is null for K02 when the table is in several sources.
- A cancelled scan is marked as partial in the HTML and JSON reports and in every file name.

### 5.7 Settings
Stored with XrmToolBox `SettingsManager`, which writes XML files in the XrmToolBox settings folder. Edited in the Settings window: thresholds (1 to 1000), sensitive words, code words, Microsoft prefixes, Microsoft tables that always get T05/T07, placeholder names, default knowledge descriptions. Only the values that differ from the defaults are stored. Remembered without the window: include system columns, and the solutions of the last scan per connection (one file per connection). A file that cannot be read is reported, the defaults are used, and the file is replaced only when the user saves the settings. Changes apply to the next scan.

AI provider settings are in the AI tab (see 5.5). The output language is chosen in the Fix tab, because it depends on the environment.

### 5.8 Help & promotion
- "Help" button opens the documentation article on mustaphaamrani.com.
- About box: author, version, GitHub link, blog link.
- No telemetry in v1.0.

## 6. Non-functional requirements

| Area | Requirement |
|---|---|
| Safety | Read-only by default. Writes only through the Fix tab after explicit confirmation, into an unmanaged solution, on customizable components only |
| Performance | Scan of 50 custom tables in under 2 minutes on a standard environment; metadata retrieved per table; one `searchstatus` call per scan |
| Resilience | Any rule that fails (permission, missing table) is reported as "Not evaluated" with the reason; the scan continues |
| Permissions | Works with System Customizer for scanning; writing requires rights to customize and publish. Document minimum privileges in README |
| Privacy | No record data leaves the environment; metadata is sent to the AI provider only when the user asks for it; API key encrypted; no telemetry |
| Localisation | UI in English v1.0; labels read in org base language |
| Accessibility | Keyboard navigation in grids, color bands always paired with text |
| Compatibility | Latest XrmToolBox; Dataverse online (v9.2). On-premises not supported |

## 7. Technical design

### 7.1 Stack [VERIFIED 2026-12-05]
- **.NET Framework 4.8**, C#, Windows Forms.
- NuGet dev reference: **`XrmToolBoxPackage`** (latest 1.2026.9.78, targets net48, brings `Microsoft.CrmSdk.CoreAssemblies` >= 9.0.2.59, `Newtonsoft.Json`, `MscrmTools.Xrm.Connection`, `Microsoft.Extensions.AI`).
- Plugin base: `PluginControlBase` + MEF export class implementing `PluginBase` with `[Export(typeof(IXrmToolBoxPlugin))]` and `ExportMetadata` (Name, Description, SmallImageBase64 32x32, BigImageBase64 80x80, BackgroundColor, PrimaryFontColor, SecondaryFontColor). `IGitHubPlugin`, `IHelpPlugin` and `IAboutPlugin` (`ShowAboutDialog`) are implemented by the control that `GetControl()` returns (`MainControl`), not by the export class: XrmToolBox looks for them only on the control. [VERIFIED on 2026-12-23 in the XrmToolBox 1.2026.9.78 source, [NewForm.Community.cs](https://github.com/MscrmTools/XrmToolBox/blob/master/XrmToolBox/New/NewForm.Community.cs)]
- LLM calls: plain `HttpClient` + `Newtonsoft.Json` against the chat-completions REST API (Azure OpenAI, OpenAI or a compatible provider such as [Google Gemini](https://ai.google.dev/gemini-api/docs/openai)). Do not ship extra AI SDK assemblies in v1.0 to avoid version conflicts with XrmToolBox. `XrmToolBox.Extensibility` 1.2026.9.78 has no type for shared AI settings.
- HTML report: embedded template resource + string replacement, no external libraries.

### 7.2 Solution structure
```
/src
  DataverseAgentReadiness/            (XrmToolBox plugin, net48)
    Plugin.cs                          MEF export + metadata
    MainControl.cs                     PluginControlBase UI
    Collectors/                        MetadataCollector, QuickFindCollector, SearchStatusCollector, KnowledgeCollector
    Model/                             ScanResult, TableInfo, ColumnInfo, Finding, Score (pure POCOs)
    Rules/                             IRule, one class per rule (T01..K03), RuleEngine
    Scoring/                           ScoreCalculator
    Ai/                                IChatClient, ChatClient, PromptBuilder, RequestPreview, ResponseParser, DescriptionGenerator
    Fix/                               FixItemBuilder, DescriptionWriter (update, check, publish), MetadataSnapshot, BackupFile, ScanUpdater
    Export/                            HtmlExporter, CsvExporter, JsonExporter, Templates/report.html
    Settings/                          PluginSettings, SecretProtector (DPAPI)
  DataverseAgentReadiness.Tests/      (MSTest or xUnit, net48)
/docs                                  README assets, screenshots, rules.md
/nuget                                 .nuspec
.github/workflows/build.yml            build + test + pack on tag
```
Rules, scoring, prompt building and parsing must be **pure and unit-testable** without a Dataverse connection (collectors map SDK metadata into the Model POCOs).

### 7.3 Packaging & publishing [VERIFIED - XrmToolBox docs]
- Publish a NuGet package: required metadata id, version (= assembly version), title, authors, iconUrl (own icon, mandatory, not the XrmToolBox one; no embedded `icon`, because nuget.org then ignores iconUrl and serves the file as `application/octet-stream`, which the XrmToolBox portal rejects), projectUrl (GitHub repo), summary/description, releaseNotes, tags containing "XrmToolBox" (e.g. `XrmToolBox Dataverse AI Copilot Governance Metadata`).
- Dependency on `XrmToolBox` (minimum version targeted), NOT on `XrmToolBoxPackage`.
- Files under `lib\<framework>\Plugins\`; only own assemblies, no CRM SDK assemblies. Use `lib\net48\Plugins\`. [VERIFIED on 2026-12-20: `MsCrmTools.MetadataBrowser` 1.2025.7.27, published by the XrmToolBox author, uses `lib/net48/Plugins/`; FetchXML Builder 1.2026.9.2 uses `lib/net472/Plugins/` with a dependency on XrmToolBox 1.2025.10.74]
- After NuGet indexing, register the tool on the XrmToolBox portal with the package id; an admin validates it (a few days).

### 7.4 Quality gates
- Unit tests: every rule with pass/fail fixtures; scoring with renormalisation; parser with valid/invalid LLM JSON; Quick Find fetchxml/layoutxml parsing with real samples.
- Manual test plan on a trial environment with: a "bad" sample solution (no descriptions, cryptic names, secured columns in Quick Find), a "good" one, and one table added as Dataverse knowledge in Copilot Studio.
- GitHub Actions on windows-latest: restore, build Release, test, pack on tag `v*`.

## 8. Acceptance criteria v1.0
1. Scanning the "bad" sample solution produces at least one finding for each rule T01-T08, C01-C06, K01-K03 and a red score.
2. Applying AI descriptions updates only the Description labels, inside the chosen unmanaged solution, publishes, and the rescan shows the description findings resolved. Accepted for v1.0 by the owner on 2026-12-20 with 7 live descriptions in 3 scenarios: one empty column, a batch of 5 (a table and 4 columns, one text edited before writing) and the replacement of an existing description (the spec first asked for 20 columns).
3. No write happens without the confirmation dialog; non-customizable components are skipped and listed.
4. HTML report opens offline and matches the on-screen scores.
5. The tool installs from the XrmToolBox Tool Library and runs on a clean XrmToolBox install.
6. README covers install, permissions, rules, scoring, privacy, AI setup, and links to the blog.

## 9. Open questions
1. Resolved: `dvtablesearchentity.entitylogicalname` stores the table logical name.
2. Closed: XrmToolBox 1.2026.9.78 exposes no shared AI settings to tools.
3. Resolved: `lib\net48\Plugins\` (see 7.3).
4. Resolved: the name "Dataverse Agent Readiness" is kept. On 2026-12-23 the package id was free on NuGet, and no tool with "readiness" in its name was found in the Tool Library.

## 10. References
- Copilot Studio - Dataverse as knowledge: https://learn.microsoft.com/microsoft-copilot-studio/knowledge-add-dataverse
- Configure Dataverse search: https://learn.microsoft.com/power-platform/admin/configure-relevance-search-organization
- Dataverse search status & statistics: https://learn.microsoft.com/power-apps/developer/data-platform/search/statistics-status
- dvtablesearch: https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/dvtablesearch
- copilotsynonyms: https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/copilotsynonyms
- copilotglossaryterm: https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/copilotglossaryterm
- XrmToolBoxPackage: https://www.nuget.org/packages/XrmToolBoxPackage/
- XrmToolBox wiki (plugin development & distribution): https://github.com/MscrmTools/XrmToolBox/wiki
