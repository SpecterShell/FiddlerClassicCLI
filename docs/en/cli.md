# CLI reference

**English** | [简体中文](../zh-Hans/cli.md) | [繁體中文](../zh-Hant/cli.md) | [日本語](../ja/cli.md) | [한국어](../ko/cli.md) | [Deutsch](../de/cli.md) | [Français](../fr/cli.md) | [Español](../es/cli.md) | [Português (Brasil)](../pt-BR/cli.md) | [Русский](../ru/cli.md) | [Italiano](../it/cli.md) | [Polski](../pl/cli.md) | [Türkçe](../tr/cli.md) | [Čeština](../cs/cli.md)

## Basics

Run `fiddler-classic-cli` or any subcommand without arguments to show help. Pass `--version` for the installed version.

Global options work on any command:

- `--json`: write structured JSON to stdout (errors stay in English JSON).
- `--locale <locale>`: override human output language for one command (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`).

Output streams:

- stdout carries only the declared output (human tables, `--json`, raw bytes with `--output -`, or `mcp stdio`).
- stderr carries errors and diagnostics.
- `@`-prefixed argument values stay literal (response files are disabled).
- Destructive commands require confirmation; pass `--yes` (`-y`) in scripts.
- Redirected stdout and `NO_COLOR` render plain ASCII tables; narrow terminals switch to stacked vertical records.

## Language

Configure the display language (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, or `cs`) stored in the `Locale` field of `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` for both the CLI and the Fiddler panel.

```powershell
# Show the saved and active display language
fiddler-classic-cli config locale show

# Save Simplified Chinese as the default language
fiddler-classic-cli config locale set zh-Hans

# Override the display language for a single command
fiddler-classic-cli status --locale en
```

## Diagnostics

Inspect local Fiddler Classic setup, connection health, and capture status.

```powershell
# Run all local environment and connection checks
fiddler-classic-cli doctor

# Write a metadata-only diagnostic report without traffic or tokens
fiddler-classic-cli doctor --output report.json

# Show live capture state, proxy port, and session counts
fiddler-classic-cli status
```

## Fiddler app

Manage current-user Fiddler Classic processes without force-killing or dismissing native dialogs.

```powershell
# List installed Fiddler Classic executables and running processes
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]

# Start Fiddler Classic with -noattach
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]

# Request a normal window close for a running Fiddler Classic process
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes

# Close and relaunch Fiddler Classic with -noattach
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

## Capture

Toggle Windows system proxy capture through Fiddler Classic without installing or trusting certificates.

```powershell
# Attach Fiddler Classic to the Windows system proxy
fiddler-classic-cli capture start

# Detach Fiddler Classic from the Windows system proxy
fiddler-classic-cli capture stop
```

## Sessions

Inspect, watch, replay, archive, and manage captured HTTP(S) sessions and WebSocket frames. Payloads are never decoded or redacted, and `.saz` paths must be absolute.

```powershell
# List captured sessions or aggregate counts, sizes, and timings (--summary)
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]

# Watch newly completed sessions until timeout or count
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]

# Show session metadata and ordered headers without reading bodies
fiddler-classic-cli sessions show <session-id>

# Write a raw request or response body to a file or stdout (-)
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->

# Compare metadata, headers, timings, and body hashes of two sessions
fiddler-classic-cli sessions diff <left-id> <right-id>

# Clear all sessions from Fiddler Classic
fiddler-classic-cli sessions clear --yes

# Remove specific session IDs from Fiddler Classic
fiddler-classic-cli sessions remove --ids 1 2 --yes

# Save all or selected sessions to a SAZ archive
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]

# Load sessions from a SAZ archive into Fiddler Classic
fiddler-classic-cli sessions load <absolute-path.saz>

# Replay a captured session through Fiddler Classic
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]

# List captured WebSocket frames for a tunnel session
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]

# Write a raw WebSocket frame payload to a file or stdout (-)
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

Examples:

```powershell
# Find slow failing API responses
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500

# Inspect metadata and headers for session 42
fiddler-classic-cli sessions show 42

# Save the raw response body of session 42 to disk
fiddler-classic-cli sessions body 42 --direction response --output response.json

# Stream raw response bytes of session 42 to stdout
fiddler-classic-cli sessions body 42 --direction response --output -

# Watch the next 3 completed POST requests as JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# Replay session 42 without conditional headers and wait for completion
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Compare the original and replayed sessions
fiddler-classic-cli sessions diff 42 43

# Save selected sessions to a SAZ archive
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# List the first 20 WebSocket frames on session 50
fiddler-classic-cli sessions websocket 50 list --limit 20

# Export frame 0 payload from session 50
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

## Filters

Filter options shared by `sessions list`, `sessions watch`, and HAR `sessions export`:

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

Export captured traffic to `curl`, `raw-http`, or HAR 1.2 without redacting headers or bodies.

```powershell
# Export one session as a cURL command or raw HTTP request
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]

# Export filtered sessions as a HAR 1.2 file
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

Examples:

```powershell
# Print a cURL command for session 42 to stdout
fiddler-classic-cli sessions export 42 --format curl --output -

# Save the exact captured wire request for session 42
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# Export up to 50 matching sessions to a HAR 1.2 file
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har

# Export a single session to HAR 1.2 using inclusive ID bounds
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

## Requests

Send `http://` or `https://` requests through Fiddler Classic (`--body` and `--body-file` are mutually exclusive, max 4 MiB).

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

Examples:

```powershell
# Send a GET request and wait for the captured session
fiddler-classic-cli request send https://api.example.test/health --wait

# Send a JSON POST request with an inline body
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait

# Upload a binary file with PUT
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

## AutoResponder

Manage Fiddler Classic AutoResponder switches and ordered rules (max 5,000 rules, evaluated directly by Fiddler).

```powershell
# Show AutoResponder switches and rule count
fiddler-classic-cli autoresponder status

# Update AutoResponder global switches
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]

# List rules in evaluation order
fiddler-classic-cli autoresponder rules list

# Append a match/action rule
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]

# Update fields on an existing rule
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]

# Move a rule to a zero-based index
fiddler-classic-cli autoresponder rules move <rule-id> <index>

# Remove a single rule
fiddler-classic-cli autoresponder rules remove <rule-id> --yes

# Clear all AutoResponder rules
fiddler-classic-cli autoresponder rules clear --yes

# Save all rules to a FARX file
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]

# Load or replace rules from a FARX file
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

Examples:

```powershell
# Add a local file response rule with 150 ms latency
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Local flags" --latency-ms 150

# Enable AutoResponder with fallthrough and per-rule latency
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency

# Inspect active rules and their IDs
fiddler-classic-cli autoresponder rules list

# Back up all AutoResponder rules to a FARX file
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

## Breakpoints

Pause, edit, resume, or abort live traffic in Fiddler Classic (one-shot by default, 30s default / 300s max hold, max 128 arms and 128 pending pauses).

```powershell
# Show active arms and currently paused sessions
fiddler-classic-cli breakpoints status

# List active breakpoint arms
fiddler-classic-cli breakpoints arms

# Arm a request or response breakpoint
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]

# Remove an active arm without resuming already paused sessions
fiddler-classic-cli breakpoints disarm <arm-id>

# List currently paused breakpoints
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]

# Wait for a newly paused breakpoint after a sequence cursor
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]

# Show metadata and headers for a paused breakpoint
fiddler-classic-cli breakpoints show <breakpoint-id>

# Modify a paused request or response before resuming
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]

# Resume a paused session
fiddler-classic-cli breakpoints resume <breakpoint-id>

# Abort a paused session
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

Examples:

```powershell
# Arm a one-shot request breakpoint for POST calls
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Wait up to 30 seconds for a matching request to pause
fiddler-classic-cli breakpoints wait --timeout 30

# Inspect the paused request
fiddler-classic-cli breakpoints show bp-1

# Inject a header and remove If-None-Match
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match

# Resume the modified request
fiddler-classic-cli breakpoints resume bp-1

# Arm a response breakpoint on HTTP 500
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60

# Wait for the 500 response to pause
fiddler-classic-cli breakpoints wait --timeout 30

# Replace the status and response body
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'

# Resume the modified response
fiddler-classic-cli breakpoints resume bp-2
```

## Daemon

Control the background daemon that relays requests and hosts managed HTTP (auto-shutdown defaults to `never`; `idle` takes `1` to `10080` minutes).

```powershell
# Start the background daemon if it is not running
fiddler-classic-cli daemon start

# Show daemon process, pipe, and shutdown policy status
fiddler-classic-cli daemon status

# Stop the background daemon and its MCP HTTP listener
fiddler-classic-cli daemon stop

# Configure automatic idle shutdown policy
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

## MCP

Run foreground MCP servers over stdio or loopback HTTP (body and WebSocket tools return at most 64 KiB per call).

Foreground stdio server:

```powershell
fiddler-classic-cli mcp stdio
```

Foreground loopback HTTP server and token management:

```powershell
# Start the foreground loopback HTTP MCP server
fiddler-classic-cli mcp http [--port 8877]

# Print the default HTTP bearer token
fiddler-classic-cli config token show

# Generate and store a new default HTTP bearer token
fiddler-classic-cli config token rotate
```

MCP tool groups (36 tools total):

- Inspection: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Actions: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Breakpoints: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

## Managed HTTP

Manage the daemon-owned MCP HTTP listener, clients, and connections (disabled and loopback-only by default, `--authentication non-loopback`, always rejects browser `Origin` headers).

```powershell
# Show saved and live managed HTTP listener status
fiddler-classic-cli mcp service status

# Configure bind mode, addresses, port, startup policy, and authentication
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]

# Enable and start the managed HTTP listener
fiddler-classic-cli mcp service enable [--yes]

# Disable and stop the managed HTTP listener
fiddler-classic-cli mcp service disable [--yes]

# List authorized named clients without printing tokens
fiddler-classic-cli mcp clients list

# Authorize a named client and print its bearer token once
fiddler-classic-cli mcp clients authorize --name "Local agent"

# Revoke a named client and disconnect its active connections
fiddler-classic-cli mcp clients deauthorize <client-id> --yes

# List active managed HTTP connections
fiddler-classic-cli mcp connections list

# Disconnect one active managed HTTP connection
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

Example:

```powershell
# Require bearer tokens even on loopback and start automatically
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled

# Start the managed HTTP listener
fiddler-classic-cli mcp service enable

# Authorize a named client for automation
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

## Scripting examples

Combine `--json` with PowerShell pipelines to automate session inspection and breakpoints.

Inspect the latest failing session:

```powershell
# Fetch the newest error session as JSON
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    # Print headers and metadata for the failed session
    fiddler-classic-cli sessions show $id
    # Save its raw response body for analysis
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

Rewrite a paused request dynamically:

```powershell
# Arm a one-shot request breakpoint
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null

# Wait for the next paused request and parse its breakpoint ID
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    # Add a trace header to the paused request
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    # Resume the modified request
    fiddler-classic-cli breakpoints resume $id
}
```

## Exit codes

Process exit codes returned by all commands:

| Code | Meaning |
| --- | --- |
| `0` | Success or help output. |
| `1` | Unexpected internal error. |
| `2` | Invalid arguments, invalid request, or protocol mismatch. |
| `3` | Fiddler Classic is not installed. |
| `4` | Fiddler Classic, bridge, or daemon is unavailable. |
| `5` | Operation rejected, item not found, conflict, or missing confirmation. |
| `6` | Operation timed out. |
