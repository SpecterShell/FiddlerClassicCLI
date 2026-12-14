# Privacy notice

**English** | [简体中文](docs/zh-Hans/PRIVACY.md) | [繁體中文](docs/zh-Hant/PRIVACY.md) | [日本語](docs/ja/PRIVACY.md) | [한국어](docs/ko/PRIVACY.md) | [Deutsch](docs/de/PRIVACY.md) | [Français](docs/fr/PRIVACY.md) | [Español](docs/es/PRIVACY.md) | [Português (Brasil)](docs/pt-BR/PRIVACY.md) | [Русский](docs/ru/PRIVACY.md) | [Italiano](docs/it/PRIVACY.md) | [Polski](docs/pl/PRIVACY.md) | [Türkçe](docs/tr/PRIVACY.md) | [Čeština](docs/cs/PRIVACY.md)

## Telemetry

Fiddler Classic CLI does not collect telemetry, analytics, usage metrics, or crash reports.

## Local data

All files written by Fiddler Classic CLI stay on your machine under the current Windows user profile:

| Path | Contents |
| --- | --- |
| `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` | MCP HTTP settings, default bearer token, SHA-256 hashes of named client tokens, daemon shutdown policy, and saved `Locale` preference (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, or `cs`). |
| `%LOCALAPPDATA%\FiddlerClassicCLI\bridge-host.json` | Installed CLI path and version used by the Fiddler panel. |
| `%LOCALAPPDATA%\Programs\FiddlerClassicCLI\` | Installed `fiddler-classic-cli.exe`. |
| `%USERPROFILE%\Documents\Fiddler2\Scripts\` | Deployed `FiddlerClassicCLI.Bridge.dll` and `FiddlerClassicCLI.Protocol.dll`. |

Exports (`sessions export`, `sessions body`, `sessions websocket ... get`), archives (`sessions save`), rule backups (`autoresponder rules save`), and diagnostic reports (`doctor --output`) are written only to paths you explicitly specify.

## Captured traffic

Captured sessions remain inside Fiddler Classic until you inspect, export, or save them.

- Fiddler Classic CLI never redacts or alters captured headers, bodies, cookies, tokens, or WebSocket frames.
- The background daemon keeps only minimal live connection metadata in memory and never persists captured URLs, headers, tokens, or bodies.
- When you connect an MCP client (such as an AI coding agent), any session metadata, headers, or payload chunks returned by MCP tools are shared with that client and whichever model provider or service it uses.

## Network calls

Fiddler Classic CLI makes no background network requests on its own. External connections happen only in these cases:

- Running `scripts/install.ps1` downloads `fiddler-classic-cli.exe` (and localized installer text when run standalone) from GitHub. Unless `-SkipSkills` is passed, it also runs `pnpx`, `pnpm`, `npx`, or `corepack` to invoke the third-party `skills` CLI, which contacts npm and GitHub and follows its own privacy policy.
- Running `request send` or `sessions replay` sends traffic through Fiddler Classic to the target URLs you choose.
- Enabling remote `mcp service` bindings exposes an HTTP listener on the interfaces you configure.
- Fiddler Classic itself is a separate Progress Telerik product with its own privacy policy and update checks.

## Diagnostics

`doctor --output` writes a metadata-only JSON file containing versions, capabilities, listener state, and fixed error messages. It excludes captured traffic, tokens, client names, LAN addresses, local paths, and raw exception text. Review the file before sharing it publicly.

## Data removal

1. Stop the daemon (`fiddler-classic-cli daemon stop`) and uninstall the extension (`fiddler-classic-cli bridge uninstall --yes`).
2. Delete `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` and `%LOCALAPPDATA%\FiddlerClassicCLI`.
3. Delete any `.saz`, `.farx`, export, or diagnostic files you saved.

## Contact

For privacy or security questions, open a [GitHub issue](https://github.com/SpecterShell/FiddlerClassicCLI/issues) or use [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new) for sensitive reports.
