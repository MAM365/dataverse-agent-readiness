# Project status

Last update: 2026-12-23. Read this first when starting a new session, then [SPEC.md](SPEC.md) (source of truth) and [rules.md](rules.md).

## Milestones
| Milestone | Status |
|---|---|
| M0 Solution skeleton | Done, pushed |
| M1 Model and collectors | Done, pushed |
| M2 Rule engine, T01-T09 and C01-C06 | Done, pushed, checked in XrmToolBox, GitHub Actions green |
| M3 Scoring and UI grids | Done, pushed, checked in XrmToolBox, GitHub Actions green |
| M4 Knowledge collector, K01-K03 | Done, pushed, checked in XrmToolBox, GitHub Actions green |
| M5 Exports and settings | Done, pushed, checked in XrmToolBox, GitHub Actions green |
| M6 AI descriptions, review and apply | Done, checked in XrmToolBox with Gemini: step 1 (generate and review) and step 2 (apply and publish, live tests 1 to 3 passed) pushed, GitHub Actions green |
| M7 Packaging, README, docs | Step 1 (package, About box, README) done, pushed, GitHub Actions green. SPEC 8 #1 acceptance check passed on 2026-12-23, then T04 and Help menu fixes, checked in XrmToolBox. README screenshot done. Final texts and local package done. Release to do |

## Done in M2
- 15 rules, one class and one test class each. Rules are pure classes: no `IOrganizationService`, no WinForms.
- Tables and columns classified as Customer, Managed or Microsoft (`OriginClassifier`).
- T05 and T07 limited to user-facing Microsoft tables (`TableScope`), with an always-include list, `RuleSettings.AlwaysIncludedMicrosoftTables`, empty by default.
- C06 ignores the Quick Find view of tables that can never be indexed.
- Origin, findings per rule and findings per table shown in the text summary.
- Release build: 0 warnings. Tests: 198 passed.

## Done in M3
- `ScoreCalculator`: table and environment scores, cap, bands. Pure, like the rules.
- Decisions by the owner: search readiness is 0 when T09 fails; a Microsoft table is scored only when it has in-scope columns; the counter of sensitive columns covers all tables and does not change the score; a table scores 74 at most when Dataverse search does not index it or is not provisioned; every table of the ticked solutions is ticked by default.
- Scope panel (solutions, table tree with search, two options), Tables and Findings grids, Environment and Details tabs, status bar.
- **Load solutions** now reads the tables of every solution at once, so ticking a solution needs no server call.
- "Include managed tables" covers tables of origin Managed only. Microsoft tables stay, although Dataverse reports many of them as managed.
- Release build: 0 warnings. Tests: 242 passed.

## Done in M4
- `DataverseKnowledgeCollector` reads the active knowledge sources, their tables, synonyms and glossary terms, once per scan.
- K01 also reports the default description that Copilot Studio fills in, seen on the test environment.
- Fixed after the first live test: the description is read from the knowledge component of the agent (`botcomponent.description`), and sources that no agent uses are ignored and listed in the Details tab.
- K01 and K03 are reported once per source and shown under each of its tables; K02 once per table. C01 is High on knowledge tables.
- Decision by the owner: K02 and K03 are Info and never change the score. The new agents experience has no synonyms or glossary, and Microsoft documents no field that tells which experience a source comes from. The knowledge sub-score depends on K01 only.
- Release build: 0 warnings. Tests: 278 passed.

## Done in M5
- Settings window. `SettingsManager` writes XML (the spec said JSON, corrected): `DataverseAgentReadiness.xml`, and one file per connection for the ticked solutions. Only values that differ from the defaults are stored. `TryLoad` returns false for a damaged file, so `SettingsStore` checks whether the file exists.
- HTML, CSV and JSON reports (`Export` folder), from the scan shown on screen. The dialog opens in the Documents folder, and `.gitignore` excludes `AgentReadiness_*` reports.
- Decisions by the owner: the sensitive column counter is split between indexed and non-indexed tables; the CSV repeats both counters on every row. C06 findings are unchanged.
- Added after the live check: `Column` and `Fixability` in the CSV, and the knowledge source id of K02 in the JSON (null when the table is in several sources). Covered by unit tests.
- The cap reason of C06 now reads "potentially sensitive columns (C06)", because the table may not be indexed.
- Release build: 0 warnings. Tests: 308 passed.

## Done in M6, step 1
- **Fix** tab, AI settings, request preview, generation (`Fix` and `Ai` folders). Nothing is written to Dataverse: there is no update code yet.
- Decisions by the owner: record data is never sent, with no option; managed components are excluded even when customizable; Azure OpenAI, OpenAI and OpenAI-compatible providers (custom base URL, with a button for Google Gemini) in v1.0. The last one was added on 2026-12-20, because the owner only has a Gemini API key.
- Gemini, from its documentation on 2026-12-20: Chat Completions (in beta), structured outputs and `Authorization: Bearer` are supported. With a fake key, the API rejected an unknown parameter but not the parameters that the tool sends. It answers HTTP 400, not 401, to a wrong key, and puts errors in a list; `ChatClient` handles both.
- `Fixability` is now `None` for managed components in the grids and exports. Findings and scores are unchanged.
- The scan also reads the languages of the environment and the descriptions in every language. The Fix tab compares with the language being written, not with the language of the user.
- Errors of the provider are cleaned, and the text of a refused key (HTTP 401 and 403, and 400 from Gemini) is never shown, because providers repeat a part of the key in it.
- Release build: 0 warnings. Tests: 347 passed. Azure OpenAI and OpenAI were called with a fake key only.
- Live test passed on 2026-12-20 with Gemini (`gemini-helium`) on Agent Readiness Samples: the preview showed metadata only, 6 of 6 suggestions on `mam_prj1`, none accepted, nothing written to Dataverse.

## Done in M6, step 2
- **Apply accepted**, confirmation, backup file, result and **Publish again** (`Fix` folder). `DescriptionWriter` is the only class that writes to Dataverse.
- Decisions by the owner: one `PublishXmlRequest` per changed table; the backup opens in the Documents folder and its name has only the date. `.gitignore` already covers it (`AgentReadiness_*.csv`).
- After each update, every property of the definition is compared with the one read before. Only the description and the modification date may differ.
- The **Default** solution is not offered as a target.
- Release build: 0 warnings. Tests: 361 passed, with a simulated Dataverse.
- Live test 1 passed on 2026-12-20, on the empty description of `mam_prj1.mam_ref_code` (Agent Readiness Samples, written to the solution of the scan):
  - **Cancel** wrote nothing: the description was still empty in Power Apps.
  - Backup file: 1 row, language 1033, old text empty, new text; no key and no environment address.
  - Result: "Updated and published: 1". Environment 43 -> 50, `mam_prj1` 18 -> 31, findings on `mam_prj1` 16 -> 14 (C01 and C04 on `mam_ref_code`). Fix tab 7 -> 6 items.
  - Power Apps: only the description changed (type, format, required level, search and form options unchanged). The solution still has 21 components: updating the column added nothing.
  - C04 disappearing is expected: C04 only checks that a numeric or code-like column has a description (rules.md, SPEC 5.3). The column still counts double in the description sub-score.
- Live test 2 passed on 2026-12-20: the 5 other items of `mam_prj1` (the table and 4 columns, one text edited by the owner) in one run.
  - Result: "Updated and published: 5", the table published once. Environment 50 -> 66, `mam_prj1` 31 -> 60 (capped by C06), findings on `mam_prj1` 14 -> 8. Fix tab: 1 item left.
  - Power Apps: only the descriptions changed (display and plural names, types and required levels unchanged). The solution still has 21 components.
- Live test 3 passed on 2026-12-20: the existing text "Contract Title" of `mam_servicecontract.mam_newcolumn` replaced.
  - **Select all empty** did not tick it and **Accept all new** was disabled: the owner ticked and accepted it by hand. The confirmation showed new: 0, replacing existing text: 1, and the backup kept "Contract Title".
  - Result: "Updated and published: 1". `mam_servicecontract` 74 -> 74 (capped: not indexed). Only the description changed.
  - A text changed in Power Apps after the scan ("Skipped") was not tried live; unit tests cover it.

## Left after M6
- Azure OpenAI and OpenAI are not tested with a real key. The README says so.

## Done in M7, step 1
- Package layout checked on 2026-12-20: `lib\net48\Plugins\`, as in `MsCrmTools.MetadataBrowser` (published by the XrmToolBox author). The dependency stays on XrmToolBox 1.2025.10.74, the same as FetchXML Builder 1.2026.9.2; the tool uses only `PluginBase`, `IGitHubPlugin`, `IHelpPlugin` and `IAboutPlugin`.
- Version 1.0.0 in `Directory.Build.props`. GitHub Actions reads it for builds that are not tagged, and uses the tag for `v*` tags.
- `.nuspec`: description matching v1.0 and real release notes, instead of "See the GitHub releases page".
- About box (`IAboutPlugin`, SPEC 5.8): name, version, author, license, GitHub and blog links, no telemetry. The Help button still opens the GitHub README. It could not be opened in XrmToolBox until the fix of 2026-12-23 below.
- README: full URLs, Install from the Tool Library, Permissions, and only Google Gemini tested with a real key. No screenshots yet.
- Decisions by the owner: SPEC 8 #1 is kept; SPEC 8 #2 is met by the 7 live descriptions of M6 (one empty column, a batch of 5 with one edit, a replacement).
- Local package checked: the nuspec, the icon, the README and `lib/net48/Plugins/DataverseAgentReadiness.dll`, nothing else.
- Release build: 0 warnings. Tests: 362 passed.

## Done in M7: acceptance check, SPEC 8 #1
- Met on 2026-12-23, live, on Agent Readiness Samples: at least one finding for each rule T01-T08, C01-C06 and K01-K03, and a red environment score (37). No code, threshold or scoring weight was changed for it.
- **T09 was not seen live**, because Dataverse search is on in the test environment. SPEC 8 #1 does not ask for it. It is covered by unit tests only.
- The sample data was prepared for this check:
  - `mam_sampleitem` (standard) added: short description, change tracking off, a number column in Quick Find, columns with no or a short description (T02, T04, T08, C01, C02, C04).
  - `mam_samplelog` (elastic) added: no description (T01). T06 does not come from the table being elastic, but from its managed property: **Can enable sync to external search index** was set to False in the classic solution editor. The new value showed only after a delay, and `CanBeChanged` is now false.
  - The 6 descriptions written on `mam_prj1` in M6 were cleared, to make it a "bad" sample again (first scan of the day: environment 52, not red). The M6 results above stay valid as a record of the live tests.
  - The description of the "Service Contract" knowledge source was shortened to 17 characters (K01).
- `CanChangeTrackingBeEnabled` must not be used to decide that a table can never be indexed. On a throwaway elastic table it was false, yet change tracking and search could be turned on (`ChangeTrackingEnabled` and `SyncToExternalSearchIndex` true in the metadata; actual search results were not checked).

## Done in M7: fixes after the acceptance check
- Decision by the owner: T04 is no longer reported on a table that can never be indexed (T06, `CanEnableSyncToExternalSearchIndex` = false only). It still counts as failed in the score, like T05.
- **Help menu and About box:** `IGitHubPlugin`, `IHelpPlugin` and `IAboutPlugin` moved from `Plugin` to `MainControl`. XrmToolBox looks for them only on the control, so its Help menu showed nothing for the tool. The unit tests checked `Plugin` and passed; they now check the control returned by `Plugin.GetControl()`.
- With `IGitHubPlugin` on the control, the XrmToolBox error dialog would offer to open a public GitHub issue filled with the error text. This is turned off, because the text may name the environment.
- Checked live on 2026-12-23 with this build: Help, Feedback and About for the tool are in the Help menu, the About box shows 1.0.0, Help opens the README (Feedback was not clicked), and the scan gives the current reference numbers below.
- Release build: 0 warnings. Tests: 366 passed.

## Done in M7: final texts and local package
- Tool description, package texts and README intro rewritten around three questions: can agents find the data, is anything sensitive exposed, are the knowledge sources well described. No logic change.
- The About box test now checks that the description is not cut off.
- Local package 1.0.0 checked: the nuspec, the icon, the README and `lib/net48/Plugins/DataverseAgentReadiness.dll`, nothing else. Every README link and the image use a full https URL.
- Release build: 0 warnings. Tests: 366 passed.

## Done in M7: 1.0.0 published, 1.0.1 prepared
- 1.0.0 is tagged and on NuGet, but the XrmToolBox portal refused it: "Logo Url is not valid". The package had an embedded `icon`, so nuget.org ignored `iconUrl` and served the icon as `application/octet-stream`. The icon of `MsCrmTools.MetadataBrowser`, which has only `iconUrl`, is served as `image/png` (both checked on nuget.org).
- 1.0.1: only `iconUrl` in the nuspec, no icon file in the package. NuGet warning NU5048 (`iconUrl` is deprecated) is ignored for the pack step only.
- New icon in 32, 80 and 128 pixels: `docs/assets`, and the two images in `Plugin.cs`, encoded from the files by script and compared with them. No logic change.
- Local package 1.0.1 checked: the nuspec, the README and `lib/net48/Plugins/DataverseAgentReadiness.dll`, nothing else.
- Release build: 0 warnings. Tests: 366 passed.

## Left in M7
1. Push `main` first, so that `iconUrl` serves the new icon, then tag `v1.0.1`, after the owner's confirmation.
2. Publish 1.0.1 on NuGet, check that its icon is served as `image/png`, then register on the XrmToolBox portal (the owner).
3. SPEC 8 #5: install from the Tool Library on a clean XrmToolBox. Possible only once the tool is listed.

Decisions by the owner on 2026-12-23:
- One README screenshot is enough for 1.0.0.
- The package id is free on NuGet, and no tool with "readiness" in its name was found in the Tool Library (SPEC 9 #4).
- The Microsoft table criterion (T05, T07) was not verified on a Sales or Service environment. It ships as a known limit, with the "Microsoft tables" list in Settings as the workaround.

## To check in 1.0.x
Not blocking for 1.0.0:
- Whether System Customizer is enough to run a scan. The README says it is not confirmed.
- The Quick Find parser on a FetchXML sample exported from a real environment.

## Ideas for 1.1
- AI suggestions for synonyms.
- Optional organization context for the AI drafts.

## Reference numbers
**Current numbers**, checked on 2026-12-23 at 12:33 with the default settings, after the fixes above:

| Scope | Expected result |
|---|---|
| Agent Readiness Samples (4 tables) | 37 findings: T01 2, T02 1, T03 1, T04 1, T05 3, T06 1, T07 3, T08 1, C01 9, C02 1, C03 4, C04 4, C05 2, C06 1, K01 1, K02 1, K03 1. `mam_samplelog` has only T01, T06, T07 and C01. `mam_prj1` 18, `mam_samplelog` 24, `mam_sampleitem` 29, `mam_servicecontract` 72, environment 37, Not ready |

The findings and all the scores were checked with the build that has the T04 and Help menu fixes. Before the T04 change, the scan had 38 findings (T04 2) and the same scores.

The Default Solution has not been scanned again since 2026-12-20. Its numbers below are out of date, because the sample tables changed.

**Older numbers**, kept as a record. Checked in XrmToolBox on the test environment on 2026-12-20, with the default settings and no knowledge source. Use them to detect regressions. A cancelled scan shows "partial: scan cancelled".

| Scope | Expected result |
|---|---|
| Default Solution (740 tables) | Customer 2, Managed 0, Microsoft 738. 40 findings: C01 5, C02 1, C03 4, C04 2, C05 2, C06 11, T01 1, T03 1, T05 2, T07 11. `account` has 3 C06 findings; `aaduser`, `workqueue` and `workflowmetadata` have none. Environment score 43, Not ready. Sensitive columns: 7 exposed to search (`account` 3, `contact` 4) and 4 on non-indexed tables (`systemuser` 2, `businessunit` 1, `mam_prj1` 1). `agentfeeditem` is not scored |
| Agent Readiness Samples | 21 findings: 16 on `mam_prj1` (including C06 on `mam_iban`) and 5 on `mam_servicecontract`. `mam_prj1` 18, `mam_servicecontract` 74 (capped: not indexed), environment 43, Not ready. Sensitive columns: 0 exposed to search, 1 on non-indexed tables |

With one classic-experience agent that uses `mam_servicecontract` as knowledge (synonyms on one column, no glossary term), checked on 2026-12-20:

| Scope | Source description of 17 characters | Source description of 50 characters or more |
|---|---|---|
| Default Solution | 43 findings: the 40 above, K01, K02, K03. Environment 38. `account` and `contact` are not used as knowledge | 42 findings: no K01. Environment 43 |
| Agent Readiness Samples | 24 findings. `mam_servicecontract` 64, environment 38. K01 names the agent | 23 findings: no K01. `mam_servicecontract` 74 (capped: not indexed), environment 43 |

The Details tab shows 1 agent source, with its description and synonyms, and 3 ignored `msft_` sources.

**After the M6 live tests** (6 descriptions written on `mam_prj1`, 1 replaced on `mam_servicecontract`), checked on 2026-12-20 with the same agent. The numbers above were taken before these writes; the Default Solution numbers have not been taken again.

| Scope | Expected result |
|---|---|
| Agent Readiness Samples | 14 findings: 8 on `mam_prj1` (1 High, 6 Medium, 1 Low) and 6 on `mam_servicecontract` (3 Medium, 1 Low, 2 Info: K02, K03). Environment 66, `mam_prj1` 60 (capped by C06), `mam_servicecontract` 74 (capped: not indexed) |

M5, checked on 2026-12-20 with the same agent and a source description of 50 characters or more:

| Scope | Environment score | Exposed to search | In Quick Find on non-indexed tables |
|---|---|---|---|
| Default Solution | 43 | 7 | 4 |
| Agent Readiness Samples | 43 | 0 | 1 |

Also checked: the HTML, CSV and JSON exports, the validation and **Restore defaults** of the Settings window, and the solutions remembered after a restart.

## Open points
**Later**
- Later: `bot.template` seems to tell the experience (`default-...` seen on a classic agent, `cliagent-...` for new ones according to a blog post). The values are not documented; check them before using them for K02 and K03.
- The README and the Help button point to the GitHub README. Point them to the documentation article on mustaphaamrani.com (spec 5.8) once it is published.

## Working rules
- Short plan, then wait for approval at the start of each milestone. Stop for feedback at the end.
- Ask before deviating from the spec, one question at a time. Never invent APIs: cite Microsoft Learn.
- Never push without the owner's confirmation. Use the repository's local git email (GitHub noreply address).
- `samples/` holds real environment exports. It is git-ignored and must never be committed.
- Exported reports (`AgentReadiness_*.csv`, `.html`, `.json`) hold environment data and must never be committed. Stage files by name and check the list before each commit.

## Build and test
```
dotnet build -c Release
dotnet test -c Release --no-build
```
To try it: close XrmToolBox, then copy `src\DataverseAgentReadiness\bin\Release\net48\DataverseAgentReadiness.dll` to `%AppData%\MscrmTools\XrmToolBox\Plugins`. If there is also a copy next to `XrmToolBox.exe`, replace it too: an old copy there can be loaded instead.
