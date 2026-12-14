# CLI reference

**English** | [简体中文](../zh-CN/cli.md)

## Basics

Run `fiddler-classic-cli` or any subcommand without arguments to show help. Pass `--version` for the installed version.

Global options work on any command:

- `--json`: write structured JSON to stdout (errors stay in English JSON).
- `--locale system|en-US|zh-CN`: override human output language for one command.

Output streams:

- stdout carries only the declared output (human tables, `--json`, raw bytes with `--output -`, or `mcp stdio`).
- stderr carries errors and diagnostics.
- `@`-prefixed argument values stay literal (response files are disabled).
- Destructive commands require confirmation; pass `--yes` (`-y`) in scripts.
- Redirected stdout and `NO_COLOR` render plain ASCII tables; narrow terminals switch to stacked vertical records.

## Language

```powershell
fiddler-classic-cli config locale show
fiddler-classic-cli config locale set zh-CN
fiddler-classic-cli status --locale en-US
```

Valid preferences are `system`, `en-US`, and `zh-CN`. Saved preferences live in `%LOCALAPPDATA%\FiddlerClassicCLI\locale.txt` and apply to both the CLI and the Fiddler panel.

## Diagnostics

```powershell
fiddler-classic-cli doctor
fiddler-classic-cli doctor --output report.json
fiddler-classic-cli status
```

`doctor` checks Fiddler installation, extension files, running process, local connection, and saved configuration. `--output` writes a metadata-only report to a new file without captured traffic or tokens.

## Fiddler app

```powershell
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

`app open` launches Fiddler Classic with `-noattach` so it does not change the Windows system proxy on startup. `app close` and `app restart` check process ownership, request a normal window close, and never force-kill Fiddler or dismiss native dialogs.

## Capture

```powershell
fiddler-classic-cli capture start
fiddler-classic-cli capture stop
```

`capture start` and `capture stop` toggle the Windows system proxy through Fiddler Classic. They do not install or trust certificates.

## Sessions

```powershell
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]
fiddler-classic-cli sessions show <session-id>
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->
fiddler-classic-cli sessions diff <left-id> <right-id>
fiddler-classic-cli sessions clear --yes
fiddler-classic-cli sessions remove --ids 1 2 --yes
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]
fiddler-classic-cli sessions load <absolute-path.saz>
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

Examples:

```powershell
# Find slow 5xx API responses and inspect one
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500
fiddler-classic-cli sessions show 42
fiddler-classic-cli sessions body 42 --direction response --output response.json

# Stream raw response bytes to stdout
fiddler-classic-cli sessions body 42 --direction response --output -

# Watch the next 3 POST requests as JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# Replay without conditional headers, then diff the old and new sessions
fiddler-classic-cli sessions replay 42 --unconditional --wait
fiddler-classic-cli sessions diff 42 43

# Save selected sessions to a SAZ archive
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# Inspect WebSocket frames on a tunnel session
fiddler-classic-cli sessions websocket 50 list --limit 20
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

Notes:

- `sessions list` returns 100 sessions by default (max 1,000) without reading headers or bodies. Add `--summary` to aggregate counts, sizes, and timings over that page.
- `sessions show` returns metadata and headers in captured order, including duplicates, without reading bodies.
- `sessions body` and `sessions websocket ... get` write raw bytes without decoding or redaction. With `--output <file> --json`, stdout prints metadata only.
- `sessions save` and `sessions load` require absolute `.saz` paths.

## Filters

Supported by `sessions list`, `sessions watch`, and multi-session HAR `sessions export`:

| Option | Meaning |
| --- | --- |
| `--min-id`, `--max-id` | Inclusive session ID bounds (`list` and HAR `export`). |
| `--method` | Exact HTTP method. |
| `--host` | Host substring. |
| `--url` | Full URL substring. |
| `--status` | Exact HTTP status code. |
| `--content-type` | Response `Content-Type` substring. |
| `--process` | Client process substring. |
| `--header-name`, `--header-value` | Exact header name / header value substring (request or response). |
| `--min-duration-ms`, `--max-duration-ms` | Duration range in milliseconds. |
| `--protocol` | Exact protocol string (for example `HTTP/1.1`). |
| `--min-body-bytes`, `--max-body-bytes` | Combined request and response body byte range. |
| `--errors-only`, `--successful-only` | Aborted or HTTP 400+ sessions only, or exclude them (mutually exclusive). |
| `--body-contains` | Exact UTF-8 substring inside a bounded body prefix. |
| `--body-direction` | Body search side: `request` or `response` (default `response`). |
| `--body-search-bytes` | Max prefix bytes searched per session (default 65,536, max 1,048,576). |

## Exports

```powershell
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

Examples:

```powershell
# Print a cURL command to stdout
fiddler-classic-cli sessions export 42 --format curl --output -

# Save the exact wire request
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# Export a filtered HAR 1.2 file (omit session-id; use --min-id/--max-id for one session)
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

Format rules:

- `curl`: requires `<session-id>`. Uses `--globoff --path-as-is --data-raw`, preserves empty headers as `Name;`, and ends with LF. Rejects `CONNECT` tunnels, whitespace-only header values, and binary bodies.
- `raw-http`: requires `<session-id>`. Writes the captured request line, exact headers, and raw body bytes.
- `har`: omits `<session-id>` and uses session filters (HAR 1.2). Preserves raw headers and byte counts, base64-encodes bodies, emits empty `cookies` arrays, and omits empty `postData`.

## Requests

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

Examples:

```powershell
fiddler-classic-cli request send https://api.example.test/health --wait
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

Sends an `http://` or `https://` request through Fiddler Classic. `--body` and `--body-file` are mutually exclusive (max 4 MiB).

## AutoResponder

```powershell
fiddler-classic-cli autoresponder status
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]
fiddler-classic-cli autoresponder rules list
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]
fiddler-classic-cli autoresponder rules move <rule-id> <index>
fiddler-classic-cli autoresponder rules remove <rule-id> --yes
fiddler-classic-cli autoresponder rules clear --yes
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

Examples:

```powershell
# Add a rule, turn AutoResponder on, and back up rules to FARX
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Local flags" --latency-ms 150
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency
fiddler-classic-cli autoresponder rules list
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

Matches and actions are evaluated by Fiddler Classic directly. Rule lists hold up to 5,000 rules.

## Breakpoints

```powershell
fiddler-classic-cli breakpoints status
fiddler-classic-cli breakpoints arms
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]
fiddler-classic-cli breakpoints disarm <arm-id>
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]
fiddler-classic-cli breakpoints show <breakpoint-id>
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]
fiddler-classic-cli breakpoints resume <breakpoint-id>
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

Examples:

```powershell
# Pause the next POST request to api.example.test, inject a header, and resume
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60
fiddler-classic-cli breakpoints wait --timeout 30
fiddler-classic-cli breakpoints show bp-1
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match
fiddler-classic-cli breakpoints resume bp-1

# Override a 500 response body during testing
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60
fiddler-classic-cli breakpoints wait --timeout 30
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'
fiddler-classic-cli breakpoints resume bp-2
```

Arms default to one-shot (`--persistent` keeps them active) and hold paused traffic for 30 seconds by default (max 300 seconds) before releasing it. Max 128 active arms and 128 pending breakpoints.

## Daemon

```powershell
fiddler-classic-cli daemon start
fiddler-classic-cli daemon status
fiddler-classic-cli daemon stop
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

The background daemon owns the managed MCP HTTP listener. Automatic shutdown defaults to `never`; `idle` accepts `1` to `10080` minutes (default `30`).

## MCP

Foreground stdio server for local MCP clients:

```powershell
fiddler-classic-cli mcp stdio
```

Foreground loopback HTTP server (always requires the bearer token from `config token show`):

```powershell
fiddler-classic-cli mcp http [--port 8877]
fiddler-classic-cli config token show
fiddler-classic-cli config token rotate
```

MCP tool groups (36 tools total):

- Inspection: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Actions: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Breakpoints: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

Body and WebSocket payload tools return at most 64 KiB per call.

## Managed HTTP

Persistent daemon-owned HTTP listener, disabled and loopback-only by default:

```powershell
fiddler-classic-cli mcp service status
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]
fiddler-classic-cli mcp service enable [--yes]
fiddler-classic-cli mcp service disable [--yes]
fiddler-classic-cli mcp clients list
fiddler-classic-cli mcp clients authorize --name "Local agent"
fiddler-classic-cli mcp clients deauthorize <client-id> --yes
fiddler-classic-cli mcp connections list
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

Example:

```powershell
# Require a bearer token even on loopback, start the service, and authorize one client
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled
fiddler-classic-cli mcp service enable
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

Security defaults:

- `--authentication` defaults to `non-loopback`, which skips the bearer token only when both ends of the socket are loopback. Use `required` on shared machines so other local accounts cannot connect without a token.
- Binding to `all` or `selected` non-loopback addresses, or setting `--authentication none`, requires `--yes`.
- Requests carrying a browser `Origin` header are always rejected.

## Scripting examples

Parse `--json` output in PowerShell to inspect the latest failing session automatically:

```powershell
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    fiddler-classic-cli sessions show $id
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

Use `--json` with `breakpoints wait` to script a request rewrite without hardcoding a breakpoint ID:

```powershell
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    fiddler-classic-cli breakpoints resume $id
}
```

## Exit codes

| Code | Meaning |
| --- | --- |
| `0` | Success or help output. |
| `1` | Unexpected internal error. |
| `2` | Invalid arguments, invalid request, or protocol mismatch. |
| `3` | Fiddler Classic is not installed. |
| `4` | Fiddler Classic, bridge, or daemon is unavailable. |
| `5` | Operation rejected, item not found, conflict, or missing confirmation. |
| `6` | Operation timed out. |
