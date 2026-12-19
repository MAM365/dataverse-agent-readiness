# Project status

Last update: 2026-12-19. Read this first when starting a new session, then [SPEC.md](SPEC.md) (source of truth) and [rules.md](rules.md).

## Milestones
| Milestone | Status |
|---|---|
| M0 Solution skeleton | Done, pushed |
| M1 Model and collectors | Done, pushed |
| M2 Rule engine, T01-T09 and C01-C06 | Coded and committed locally. Not pushed: waiting for the final check in XrmToolBox |
| M3 Scoring and UI grids | Not started |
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

## Left in M2
1. Check the last changes in XrmToolBox. On the test environment's Default Solution (740 tables), expect Customer 2, Managed 0, Microsoft 738, and 40 findings: C01 5, C02 1, C03 4, C04 2, C05 2, C06 11, T01 1, T03 1, T05 2, T07 11.
2. Push to `origin/main` once the owner confirms, then check GitHub Actions.

Those numbers come from replaying an exported scan through the compiled rules, except C05: choice options are not in the export, so its 2 findings are carried over from the live scan.

## Open points
**M3**
- Ask the owner: the spec gives the search-readiness sub-score as both "N/A" and "0" when T09 fails.
- Ask the owner: how Microsoft tables count in the score.
- When the repository becomes public, the icon URL in the `.nuspec` starts to resolve. Remind the owner.

**Later**
- M4: verify the table-name column of `dvtablesearchentity`.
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
