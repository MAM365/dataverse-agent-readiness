# Dataverse Agent Readiness

An open-source [XrmToolBox](https://www.xrmtoolbox.com/) tool that checks whether your Dataverse environment is ready for AI agents. It answers three questions:

- **Can agents find this data?** It checks Dataverse search, change tracking, and the columns searched by Quick Find views.
- **Is anything sensitive exposed?** It lists potentially sensitive columns that are in the search index or in a Quick Find view.
- **Are the knowledge sources well described?** It checks the description, synonyms and glossary of the Dataverse knowledge sources used by your Copilot Studio agents.

It also checks the names and descriptions of tables, columns and choices, and can draft table and column descriptions with AI for you to review.

You get a score per table and for the whole scan, and a list of findings with what to do about them. The tool reads metadata and agent knowledge settings, never business records.

![Main screen: environment score, tables and findings](https://raw.githubusercontent.com/MAM365/dataverse-agent-readiness/main/docs/assets/main-screen.png)

> **Status:** 1.0.0 is the first public version. New tools are validated before they appear in the XrmToolBox Tool Library. If you do not find this one there, [build it from source](https://github.com/MAM365/dataverse-agent-readiness#build-from-source).

## Try the current build
1. Connect to an environment, then click **Load solutions**.
2. Tick one or more solutions. Their tables are listed below, all ticked: untick the ones you do not want to scan. The search box only filters the list.
3. Click **Scan**. To stop a long scan, click **Cancel** in the toolbar: the current table is finished and the result is marked as partial.
4. Read the environment score and the numbers of potentially sensitive columns, then select a table to see its findings. The **Environment** tab lists environment findings and anything that could not be evaluated. The **Details** tab shows the collected metadata as text.
5. Click **Export** to save the result as HTML, CSV or JSON.

### AI descriptions
Optional. The tool can suggest descriptions for tables and columns that have none, or a weak one, then write the ones you accept. **Nothing is written before you confirm.**
1. In **Settings**, tab **AI**, choose Azure OpenAI, OpenAI, or **OpenAI-compatible (custom base URL)**, and enter your own deployment or model name and API key. For Google Gemini, choose the last one and click **Use the Google Gemini address**. The model must support structured outputs. For version 1.0, only Google Gemini (through the OpenAI-compatible provider) was tested with a real key. Azure OpenAI and OpenAI were tested only with a fake key: the requests and the error handling are checked, but not with a real answer.
2. After a scan, open the **Fix** tab and tick the descriptions you want, or click **Select all empty**.
3. Click **Generate**. Before the first call, a window shows exactly what is sent. Your provider may charge you for the calls.
4. Compare the current and suggested texts, edit them if needed, and tick **Accept** for the ones you want.
5. Click **Apply accepted**. A window shows the environment, every old and new text, and the tables to publish. Choose the unmanaged solution that receives the changes, save the old texts to a file if you may need them, then click **Write and publish**.

Only the description changes, in the language you chose. An item is skipped if its description changed since the scan. **Publishing a table also publishes the pending changes of other people on it**, and can interfere with normal operation: in production, choose a quiet time. There is no automatic undo. Try it on a test environment first.

Managed or non-customizable tables and columns are listed but cannot be updated.

### Settings
Use **Settings** to change the thresholds and word lists of the rules, for example to add sensitive words in your language. Changes apply to the next scan. The settings are saved in the XrmToolBox settings folder, with the solutions of your last scan for each connection.

The score is explained in [rules.md](https://github.com/MAM365/dataverse-agent-readiness/blob/main/docs/rules.md#scoring).

The Dataverse search status needs an OAuth, client secret or certificate connection.

## Permissions
- **Scan:** read access to the metadata of tables, columns, views and solutions, and to the agent knowledge sources. System Customizer should be enough; this is not confirmed yet.
- **Apply AI descriptions:** the right to customize the tables concerned and to publish customizations, for example System Customizer or System Administrator, and an unmanaged solution that contains them.

## Install
1. In XrmToolBox, open the **Tool Library**.
2. Search for **Dataverse Agent Readiness**, tick it and click **Install**.
3. Open the tool and connect to an environment.

If you do not find the tool there, build it from source (see below). With the tool open, **Help** > **About Dataverse Agent Readiness** in XrmToolBox shows the version, the author and the links.

Documentation and source: https://github.com/MAM365/dataverse-agent-readiness#readme

## Features
**Available now**
- Readiness score per table and for the whole scan, explained in [rules.md](https://github.com/MAM365/dataverse-agent-readiness/blob/main/docs/rules.md#scoring).
- 18 [rules](https://github.com/MAM365/dataverse-agent-readiness/blob/main/docs/rules.md) on descriptions, naming, Dataverse search, Quick Find, sensitive columns and Copilot Studio knowledge sources, with remediation steps.
- Number of potentially sensitive columns exposed to search, and in Quick Find on tables that are not indexed.
- HTML, CSV and JSON reports.
- Settings for the thresholds and word lists.
- AI suggestions for table and column descriptions, with your own key for Azure OpenAI, OpenAI or an OpenAI-compatible provider such as Google Gemini, reviewed side by side, and written to an unmanaged solution you choose.

## Known limits
- **Microsoft tables:** the choice of Microsoft tables checked for search indexing (T05) and Quick Find (T07) was not verified on a Sales or Service environment. If a Microsoft table you use is not checked, add its logical name in **Settings**, tab **Microsoft tables**, then scan again.
- **Sensitive columns:** they are detected from column security and from words in their names, in English by default. The tool can miss some and report harmless ones.
- The other limits are listed in [rules.md](https://github.com/MAM365/dataverse-agent-readiness/blob/main/docs/rules.md#known-limits).

## Privacy
The tool reads metadata and the configuration of agent knowledge sources. It reads no business records. It writes only the descriptions you accept and confirm. No telemetry.

**AI descriptions** are off until you set up a provider. When you click **Send** or **Generate**, the tool sends names, types, lookup targets, choice labels and existing descriptions of the tables and columns concerned. It never sends record data, the name or address of the environment, agent names or user names. Your API key is encrypted for your Windows user and is never shown, exported or logged.

The provider processes what is sent under its own terms. [Azure OpenAI](https://learn.microsoft.com/azure/foundry/responsible-ai/openai/data-privacy) does not use it to train models, but may keep a sample for abuse review, and "Global" deployments may process it in any region. [OpenAI](https://developers.openai.com/api/docs/guides/your-data) does not train on it by default, and keeps abuse monitoring logs for up to 30 days by default.

> **Free tiers:** some providers may use your prompts to improve their products and let people review them. This is the case of the [Gemini API free tier](https://ai.google.dev/gemini-api/terms) (the terms differ in the European Economic Area, Switzerland and the United Kingdom). Use a paid tier for real environments.

With a custom base URL, what is sent goes to the address you enter: use only a provider you trust, and read its terms.

Reports and backups of descriptions are saved only where you choose. They contain the address of your environment, the names and descriptions of your tables and columns, and the names of your agents. Check them before sharing.

## Build from source
Requirements: Windows and the .NET SDK (8 or later). Visual Studio is not required, because the .NET Framework 4.8 reference assemblies come from NuGet.

```
dotnet build DataverseAgentReadiness.sln -c Release
dotnet test DataverseAgentReadiness.sln -c Release
dotnet pack src/DataverseAgentReadiness/DataverseAgentReadiness.csproj -c Release -o artifacts
```

To try a local build, close XrmToolBox and copy `src/DataverseAgentReadiness/bin/Release/net48/DataverseAgentReadiness.dll` into `%AppData%\MscrmTools\XrmToolBox\Plugins`. Then start XrmToolBox and open **Dataverse Agent Readiness**.

## License
[MIT](https://github.com/MAM365/dataverse-agent-readiness/blob/main/LICENSE) - (c) Mustapha Amrani - [mustaphaamrani.com](https://mustaphaamrani.com)
