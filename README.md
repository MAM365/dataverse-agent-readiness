# Dataverse Agent Readiness

An open-source [XrmToolBox](https://www.xrmtoolbox.com/) tool that answers one question:
**is this Dataverse data understandable and safe for an AI agent to use?**

It scans table, column and choice metadata, Quick Find views, the Dataverse search status and the Dataverse knowledge sources of your agents. It scores readiness per table and for the whole scan, and lists findings with what to do about them.

> **Status:** early development (milestone M5). Not released yet: build it from source to try it.

## Try the current build
1. Connect to an environment, then click **Load solutions**.
2. Tick one or more solutions. Their tables are listed below, all ticked: untick the ones you do not want to scan. The search box only filters the list.
3. Click **Scan**. To stop a long scan, click **Cancel** in the toolbar: the current table is finished and the result is marked as partial.
4. Read the environment score and the numbers of potentially sensitive columns, then select a table to see its findings. The **Environment** tab lists environment findings and anything that could not be evaluated. The **Details** tab shows the collected metadata as text.
5. Click **Export** to save the result as HTML, CSV or JSON.

Use **Settings** to change the thresholds and word lists of the rules, for example to add sensitive words in your language. Changes apply to the next scan. The settings are saved in the XrmToolBox settings folder, with the solutions of your last scan for each connection.

The score is explained in [rules.md](docs/rules.md#scoring).

The Dataverse search status needs an OAuth, client secret or certificate connection.

Minimum privileges for reading: System Customizer should be enough. This still needs to be confirmed on a trial environment.

## Install
Coming soon from the XrmToolBox Tool Library.

Documentation and source: https://github.com/MAM365/dataverse-agent-readiness#readme

## Features
**Available now**
- Readiness score per table and for the whole scan, explained in [rules.md](docs/rules.md#scoring).
- 18 [rules](docs/rules.md) on descriptions, naming, Dataverse search, Quick Find, sensitive columns and Copilot Studio knowledge sources, with remediation steps.
- Number of potentially sensitive columns exposed to search, and in Quick Find on tables that are not indexed.
- HTML, CSV and JSON reports.
- Settings for the thresholds and word lists.

**Planned for v1.0**
- AI-assisted descriptions (Azure OpenAI or an OpenAI-compatible endpoint). You review every suggestion, and only accepted ones are written, into an unmanaged solution you choose.

## Privacy
The current version only reads metadata and the configuration of agent knowledge sources. It writes nothing to Dataverse and reads no business records. No telemetry.

Reports are saved only where you choose. They contain the address of your environment, the names and descriptions of your tables and columns, and the names of your agents. Check them before sharing.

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
