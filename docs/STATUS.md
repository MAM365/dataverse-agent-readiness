# Project status

Last update: 2026-12-20. Read this first when starting a new session, then [SPEC.md](SPEC.md) (source of truth) and [rules.md](rules.md).

## Milestones
| Milestone | Status |
|---|---|
| M0 Solution skeleton | Done, pushed |
| M1 Model and collectors | Done, pushed |
| M2 Rule engine, T01-T09 and C01-C06 | Done, pushed, checked in XrmToolBox, GitHub Actions green |
| M3 Scoring and UI grids | Coded and committed locally. Not pushed: waiting for the check in XrmToolBox |
| M4 Knowledge collector, K01-K03 | Not started |
| M5 Exports and settings | Not started |
| M6 AI descriptions, review and apply | Not started |
| M7 Packaging, README, docs | Not started |

## Done in M2
- 15 rules, one class and one test class each. Rules are pure classes: no `IOrganizationService`, no WinForms.
- Tables and columns classified as Customer, Managed or Microsoft (`OriginClassifier`).
- T05 and T07 limited to user-facing Microsoft tables (`TableScope`), with an always-include list, `RuleSettings.AlwaysIncludedMicrosoftTables`, empty by default.
- C06 ignores the Quick Find view of tables that can never be indexed.
- Origin, findings per rule and findings per table shown in the text summary.
- Release build: 0 warnings. Tests: 198 passed.

## Done in M3
- `ScoreCalculator`: table and environment scores, cap, bands. Pure, like the rules.
- Decisions by the owner: search readiness is 0 when T09 fails; a Microsoft table is scored only when it has in-scope columns; the counter of sensitive columns covers all tables and does not change the score; a table not indexed by Dataverse search scores 74 at most; every table of the ticked solutions is ticked by default.
- Scope panel (solutions, table tree with search, two options), Tables and Findings grids, Environment and Details tabs, status bar.
- **Load solutions** now reads the tables of every solution at once, so ticking a solution needs no server call.
- "Include managed tables" covers tables of origin Managed only. Microsoft tables stay, although Dataverse reports many of them as managed.
- Release build: 0 warnings. Tests: 241 passed.

## Left in M3
1. Check in XrmToolBox: reference numbers below, plus the expected scores: `mam_prj1` 18, `mam_servicecontract` 74 (capped), environment 43. Sensitive columns: 11 on the Default Solution, 1 on Agent Readiness Samples.
2. On the Default Solution, check that `agentfeeditem` and the four `datalake...` tables show "Not scored". They have Microsoft columns with an unusual prefix (e.g. `group_type`). If Dataverse reports these columns as unmanaged, they are classified as Customer: the tables score 100 and the environment rises well above 43. The exported scan does not tell.
3. Push once the owner confirms, then check GitHub Actions.

## Reference numbers
Checked in XrmToolBox on the test environment on 2026-12-20, with the default settings. Use them to detect regressions.

| Scope | Expected result |
|---|---|
| Default Solution (740 tables) | Customer 2, Managed 0, Microsoft 738. 40 findings: C01 5, C02 1, C03 4, C04 2, C05 2, C06 11, T01 1, T03 1, T05 2, T07 11. `account` has 3 C06 findings; `aaduser`, `workqueue` and `workflowmetadata` have none |
| Agent Readiness Samples | 21 findings: 16 on `mam_prj1` (including C06 on `mam_iban`) and 5 on `mam_servicecontract` |

## Open points
**M3**
- Ask the owner: when search is not provisioned (T09), the 74 cap does not apply, so a perfect table scores 76, "Agent ready".
- When the repository becomes public, the icon URL in the `.nuspec` starts to resolve. Remind the owner.

**Later**
- M4: verify the table-name column of `dvtablesearchentity`.
- M5: include the sensitive column counter in the HTML, CSV and JSON exports.
- M5: save and edit `RuleSettings` with `SettingsManager`. Until then, every rule setting, including the always-include list, can only be changed in code.
- M6: verify the retrieve-then-update pattern for descriptions.
- Before v1.0: validate the Microsoft table criterion on a Sales or Service environment (see "Known limits" in rules.md).
- Not verified yet: whether System Customizer is enough to run a scan; the Quick Find parser on a FetchXML sample exported from a real environment.

## Working rules
- Short plan, then wait for approval at the start of each milestone. Stop for feedback at the end.
- Ask before deviating from the spec, one question at a time. Never invent APIs: cite Microsoft Learn.
- Never push without the owner's confirmation. Use the repository's local git email (GitHub noreply address).
- `samples/` holds real environment exports. It is git-ignored and must never be committed.

## Build and test
```
dotnet build -c Release
dotnet test -c Release --no-build
```
To try it: close XrmToolBox, then copy `src\DataverseAgentReadiness\bin\Release\net48\DataverseAgentReadiness.dll` to `%AppData%\MscrmTools\XrmToolBox\Plugins`.
