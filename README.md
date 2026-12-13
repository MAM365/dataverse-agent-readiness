# Dataverse Agent Readiness

An open-source [XrmToolBox](https://www.xrmtoolbox.com/) tool that answers one question:
**is this Dataverse data understandable and safe for an AI agent to use?**

It scans table, column and choice metadata, Quick Find views, Dataverse search and Copilot knowledge configuration. It scores readiness per table, solution and environment, lists actionable findings, and can generate missing descriptions with an LLM. Generated descriptions are reviewed by a human and written to an unmanaged solution.

> **Status:** early development (milestone M0, solution skeleton). Nothing is scanned yet.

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
