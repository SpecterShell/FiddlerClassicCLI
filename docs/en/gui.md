# Fiddler panel

**English** | [简体中文](../zh-Hans/gui.md) | [繁體中文](../zh-Hant/gui.md) | [日本語](../ja/gui.md) | [한국어](../ko/gui.md) | [Deutsch](../de/gui.md) | [Français](../fr/gui.md) | [Español](../es/gui.md) | [Português (Brasil)](../pt-BR/gui.md) | [Русский](../ru/gui.md) | [Italiano](../it/gui.md) | [Polski](../pl/gui.md) | [Türkçe](../tr/gui.md) | [Čeština](../cs/gui.md)

After installation, the extension adds a `Fiddler Classic CLI` tab inside Fiddler Classic (also available under `Tools -> Fiddler Classic CLI`). It manages the persistent daemon and MCP HTTP listener through three subtabs: `MCP`, `Named pipes`, and `Settings`.

## MCP

![MCP tab in the Fiddler Classic CLI panel](../images/gui-mcp-tab.webp)

Configure the managed MCP HTTP listener, copy endpoint URLs, and manage clients and active connections:

- **Enable MCP HTTP**: starts or stops the daemon-hosted MCP HTTP listener. Remote access, disabling authentication, and disconnecting active clients prompt for confirmation.
- **Bind**: selects which local addresses the listener binds to:
  - `Loopback`: binds only to `127.0.0.1` (default).
  - `All IPv4`: binds to loopback and all active local IPv4 interfaces.
  - `Selected`: lets you pick up to 16 local IPv4 adapters from the checklist (saved addresses stay listed even when an adapter is unavailable).
- **Port**: TCP port for the listener (`1` to `65535`, default `8877`).
- **Apply / Discard / Refresh**: saves pending listener changes (restarting the listener if enabled), reverts unsaved edits, or refreshes status, clients, and connections. Pending edits must be applied or discarded before enabling MCP HTTP.
- **MCP addresses**: shows the copyable loopback URL and, when bound beyond loopback, copyable LAN IPv4 URLs.
- **Authorized clients**: lists the default CLI token and named clients with creation time, last seen time, and active connection count.
  - `Authorize client`: creates a named client (`1` to `64` characters) and shows its bearer token once.
  - `Deauthorize`: revokes the selected client and disconnects its active connections.
  - `Rotate default token`: replaces the default CLI bearer token and disconnects clients using it.
- **Active connections**: lists open HTTP transport connections with remote endpoint, authorization state (`Authorized`, `Anonymous`, `Pending`, `Rejected`, or `Mixed`), client names, timestamps, request counts, and a `Disconnect` action.

## Named pipes

![Named pipes tab in the Fiddler Classic CLI panel](../images/gui-named-pipes-tab.webp)

Read-only diagnostics for local IPC:

- **Bridge**: shows the bridge listener state (`Listening`, `Starting`, `Retrying`, `Stopped`, or `Unavailable`) and its copyable named-pipe path.
- **Daemon**: shows whether the CLI daemon pipe is responding, its copyable named-pipe path, and the daemon process ID (`PID`).
- **Protocols**: shows the bridge and daemon named-pipe protocol versions.
- **Access**: confirms that named pipes are restricted to the current Windows user.
- **Refresh pipes**: checks pipe status without starting the daemon or changing listener settings.

## Settings

![Settings tab in the Fiddler Classic CLI panel](../images/gui-settings-tab.webp)

Configure language, MCP startup and authentication defaults, and daemon lifecycle:

- **Language**: selects `System` or any of the 14 supported languages (`English`, `简体中文`, `繁體中文`, `日本語`, `한국어`, `Deutsch`, `Français`, `Español`, `Português (Brasil)`, `Русский`, `Italiano`, `Polski`, `Türkçe`, `Čeština`). `Apply language` saves `Locale` to `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` and updates the panel immediately without changing Fiddler Classic's own UI language.
- **MCP settings**:
  - `Startup`: chooses whether MCP HTTP starts as `Enabled`, `Disabled`, or in its `Last state` when Fiddler loads or the daemon starts.
  - `Authentication`: selects `Non-loopback only` (default: loopback-to-loopback connections skip bearer auth while other connections require a token), `Require for all` (authenticates loopback connections too), or `No authentication` (gives every reachable client full MCP access). Disable MCP HTTP before changing authentication mode.
  - `Save settings` / `Discard settings`: persists or reverts startup and authentication edits.
- **Daemon**:
  - Shows live daemon status, idle duration, and active operation count.
  - `Shutdown`: chooses `Never` (stays running until stopped manually) or `On idle` (stops after the configured inactivity period when no CLI work or MCP requests are active).
  - `Idle (min)`: inactivity timeout in minutes (`1` to `10080`, default `30`) used with `On idle`.
  - `Save policy` / `Discard policy`: saves or reverts shutdown policy edits.
  - `Start daemon` / `Stop daemon`: starts or reconnects to the daemon, or stops the daemon and MCP HTTP after confirmation while leaving Fiddler open and saved settings intact.
- **Versions**: displays installed versions for Fiddler Classic, the bridge extension, the wire protocols, the configured CLI host, and the running daemon.
- **Documentation**: opens the GitHub repository and localized documentation for the active panel language.
