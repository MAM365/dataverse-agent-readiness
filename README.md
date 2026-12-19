# Dataverse Agent Readiness

An open-source [XrmToolBox](https://www.xrmtoolbox.com/) tool that answers one question:
**is this Dataverse data understandable and safe for an AI agent to use?**

It scans table, column and choice metadata, Quick Find views, Dataverse search and Copilot knowledge configuration. It scores readiness per table, solution and environment, lists actionable findings, and can generate missing descriptions with an LLM. Generated descriptions are reviewed by a human and written to an unmanaged solution.

> **Status:** early development (milestone M2). The tool reads metadata, checks it against 15 [rules](docs/rules.md) and shows the findings in a plain-text summary. Scoring and result grids come next.

## Try the current build
1. Connect to an environment, then click **Load solutions**.
2. Tick one or more solutions and click **Collect**. To stop a long run, click **Cancel** in the toolbar: the current table is finished and the tables already collected are shown.
3. The summary starts with the number of findings per rule. It then lists, for each table: its origin (Customer, Managed or Microsoft), its findings, its description, change tracking, Dataverse search settings, custom columns and their descriptions, the Quick Find Find and View columns, and the columns in the search index. Anything that could not be read is listed under "Not evaluated". Solution components that match no existing table are only counted.

The Dataverse search status needs an OAuth, client secret or certificate connection.

Minimum privileges for reading: System Customizer should be enough. This still needs to be confirmed on a trial environment.

## Install
Coming soon from the XrmToolBox Tool Library.

Documentation: https://mustaphaamrani.com/dataverse-agent-readiness/ - Source: https://github.com/MAM365/dataverse-agent-readiness

## Features (planned for v1.0)
- Readiness score per table, solution and environment, with findings and remediation steps.
- Rules for descriptions, naming, Dataverse search, Quick Find, sensitive columns and Copilot knowledge.
- HTML, CSV and JSON reports.
- AI-assisted descriptions (Azure OpenAI or an OpenAI-compatible endpoint). You review every suggestion, and only accepted ones are written, into an unmanaged solution you choose.

## Privacy
Read-only by default. No record data is sent anywhere unless you opt in. No telemetry.

## Build from source
Requirements: Windows and the .NET SDK (8 or later). Visual Studio is not required, because the .NET Framework 4.8 reference assemblies come from NuGet.

```
dotnet build DataverseAgentReadiness.sln -c Release
dotnet test DataverseAgentReadiness.sln -c Release
dotnet pack src/DataverseAgentReadiness/DataverseAgentReadiness.csproj -c Release -o artifacts
```

To try a local build, close XrmToolBox and copy `src/DataverseAgentReadiness/bin/Release/net48/DataverseAgentReadiness.dll` into `%AppData%\MscrmTools\XrmToolBox\Plugins`. Then start XrmToolBox and open **Dataverse Agent Readiness**.

## License
[MIT](LICENSE) - (c) Mustapha Amrani - [mustaphaamrani.com](https://mustaphaamrani.com)
