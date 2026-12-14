# Fiddler Classic CLI

**English** | [简体中文](docs/zh-Hans/README.md) | [繁體中文](docs/zh-Hant/README.md) | [日本語](docs/ja/README.md) | [한국어](docs/ko/README.md) | [Deutsch](docs/de/README.md) | [Français](docs/fr/README.md) | [Español](docs/es/README.md) | [Português (Brasil)](docs/pt-BR/README.md) | [Русский](docs/ru/README.md) | [Italiano](docs/it/README.md) | [Polski](docs/pl/README.md) | [Türkçe](docs/tr/README.md) | [Čeština](docs/cs/README.md)

Command line interface and MCP server for Fiddler Classic 5.x and 6.x on Windows. Inspect captured traffic, replay requests, edit AutoResponder rules, and control breakpoints from scripts or AI agents.

Not affiliated with Progress Telerik. Fiddler Classic remains the capture engine.

![Fiddler Classic with Fiddler Classic CLI listing and inspecting a captured session](docs/images/cli-sessions-preview.webp)

## Requirements

- Windows x64
- Fiddler Classic 5.x or 6.x

## Install

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

This downloads `fiddler-classic-cli.exe` from the latest GitHub release, checks its SHA-256 digest, installs it to `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`, updates your user `PATH`, installs the Fiddler extension, and installs the agent skill when `pnpx`, `pnpm`, `npx`, or `corepack` is available (pass `-SkipSkills` to opt out). Review [install.ps1](scripts/install.ps1) before running it.

Restart Fiddler Classic after installing. On first launch, Fiddler may ask you to confirm two unverified extension files (`FiddlerClassicCLI.Bridge.dll` and `FiddlerClassicCLI.Protocol.dll`). Allow them, then check the connection:

```powershell
# Check Fiddler installation, extension files, and local connection
fiddler-classic-cli doctor

# Show Fiddler capture state and current session counts
fiddler-classic-cli status
```

See [installation](docs/en/installation.md) for offline installs, custom paths, and verification with `gh attestation verify`.

## Quick start

Capture and inspect traffic:

```powershell
# Launch Fiddler Classic without attaching the system proxy
fiddler-classic-cli app open

# Attach Fiddler Classic to the Windows system proxy
fiddler-classic-cli capture start

# List captured sessions matching a host
fiddler-classic-cli sessions list --host example.test

# Show metadata and ordered headers for session 1
fiddler-classic-cli sessions show 1

# Save the raw response body of session 1 to disk
fiddler-classic-cli sessions body 1 --direction response --output response.bin

# Detach Fiddler Classic from the Windows system proxy
fiddler-classic-cli capture stop
```

Filter failed calls and watch new traffic:

```powershell
# List up to 20 aborted or HTTP 400+ sessions for a host
fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 20

# Summarize session counts, sizes, and timings without reading bodies
fiddler-classic-cli sessions list --host api.example.test --summary

# Stream the next 5 completed POST sessions as JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 5 --jsonl
```

Replay, compare, and export sessions:

```powershell
# Replay session 42 without conditional headers and wait for completion
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Compare metadata, headers, timings, and body hashes of two sessions
fiddler-classic-cli sessions diff 41 42

# Export session 42 as a cURL command
fiddler-classic-cli sessions export 42 --format curl --output request.sh

# Export matching sessions as a HAR 1.2 archive
fiddler-classic-cli sessions export --format har --host api.example.test --output trace.har
```

Stub an endpoint with AutoResponder:

```powershell
# Add a rule returning HTTP 200 for an exact URL
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/health" "200" --comment "Local stub"

# Enable AutoResponder while letting unmatched requests reach the network
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough
```

Pause and modify a live request with a breakpoint:

```powershell
# Arm a one-shot request breakpoint held for up to 60 seconds
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Wait up to 30 seconds for a matching request to pause
fiddler-classic-cli breakpoints wait --timeout 30

# Add a header and replace the body of paused breakpoint bp-1
fiddler-classic-cli breakpoints update bp-1 -H "X-Debug: 1" --body '{"override":true}'

# Resume paused breakpoint bp-1
fiddler-classic-cli breakpoints resume bp-1
```

More examples are in the [CLI reference](docs/en/cli.md).

## Commands

Run `fiddler-classic-cli` or any subcommand without arguments to print help. Add `--json` for machine output, or `--locale <locale>` (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) to override language for one call.

```text
doctor | status
app detect|open|close|restart
capture start|stop
sessions list|watch|show|body|clear|remove|save|load|replay|export|diff|websocket
request send
autoresponder status|configure|rules
breakpoints status|arms|arm|disarm|list|wait|show|update|resume|abort
bridge install|uninstall
daemon start|status|stop|configure
mcp stdio|http|service|clients|connections
config token|locale
```

Key behavior:

- `sessions list` returns 100 sessions by default (max 1,000), and `--summary` aggregates counts, sizes, and timings without reading headers or bodies.
- `sessions show` prints metadata and headers in original order without reading bodies.
- `sessions body` and `sessions websocket ... get` stream raw bytes; `--output -` writes only payload bytes to stdout.
- `sessions export` writes `curl`, `raw-http`, or `har`.
- `app open` starts Fiddler with `-noattach`; `app close` and `app restart` request a normal window close after confirmation.
- Destructive commands require confirmation (`--yes` when non-interactive).

See the [CLI reference](docs/en/cli.md) for flags, filters, and exit codes.

## MCP

### Stdio

```json
{
  "mcpServers": {
    "fiddler-classic-cli": {
      "command": "C:\\path\\to\\fiddler-classic-cli.exe",
      "args": ["mcp", "stdio"]
    }
  }
}
```

### HTTP

Run a foreground loopback server (always requires a bearer token from `config token show`):

```powershell
fiddler-classic-cli mcp http
```

Or run the persistent daemon listener (disabled and loopback-only by default):

```powershell
# Configure the managed MCP HTTP listener on loopback port 8877
fiddler-classic-cli mcp service configure --bind loopback --port 8877

# Start the managed MCP HTTP listener
fiddler-classic-cli mcp service enable

# Create a named client credential and print its bearer token once
fiddler-classic-cli mcp clients authorize --name "Local agent"
```

### Tools

- Inspection: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Actions: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Breakpoints: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

Payload tools return 64 KiB chunks separately from metadata.

## Fiddler panel

The extension adds a `Fiddler Classic CLI` tab inside Fiddler Classic (`Tools -> Fiddler Classic CLI`) to manage the persistent MCP HTTP listener, authorized clients, active connections, named pipes, language, and daemon shutdown policy.

![MCP tab in the Fiddler Classic CLI panel](docs/images/gui-mcp-tab.webp)

![Settings tab in the Fiddler Classic CLI panel](docs/images/gui-settings-tab.webp)

See the [Fiddler panel guide](docs/en/gui.md) for all controls across the `MCP`, `Named pipes`, and `Settings` tabs.

## Skills

An Agent Skill lives at [skills/fiddler-classic-cli](skills/fiddler-classic-cli/SKILL.md). `install.ps1` installs it automatically when `pnpx`, `pnpm`, `npx`, or `corepack` is on `PATH` (skip with `-SkipSkills`), or you can install it directly:

```powershell
npx skills add SpecterShell/FiddlerClassicCLI --skill fiddler-classic-cli
```

## Security

Captured traffic is never redacted or modified, so output can contain passwords, cookies, and tokens. Treat stdout, exports, and SAZ files as sensitive data.

- Local IPC and saved tokens are restricted to the current Windows user.
- Remote MCP HTTP bindings and anonymous `none` auth require explicit confirmation.
- `capture start|stop` only toggles the Windows system proxy and never installs or trusts certificates.

See [SECURITY.md](SECURITY.md) for security policy and [PRIVACY.md](PRIVACY.md) for privacy details.

## Docs

- [Installation](docs/en/installation.md)
- [Fiddler panel](docs/en/gui.md)
- [CLI reference](docs/en/cli.md)
- [Feature types](docs/en/feature-types.md)

## Build

Requires the .NET 10 SDK and a local Fiddler Classic install (`-p:FiddlerInstallDir="C:\path\to\Fiddler"` if installed outside the default path):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Install the local build with `./scripts/install-local.ps1`.

## License

Copyright 2026 SpecterShell. [Apache License 2.0](LICENSE).
