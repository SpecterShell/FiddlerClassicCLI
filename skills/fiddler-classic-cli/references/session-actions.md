# Session actions

These commands modify session state, write sensitive files, or send traffic. Confirm scope before running them.

## `sessions clear`

Remove all captured sessions. Ask for explicit user approval first.

```powershell
& $cliPath sessions clear [--yes] [--json]
```

## `sessions remove`

Remove only the specified session IDs. Fails if any ID is missing.

```powershell
& $cliPath sessions remove --ids <id...> [--yes] [--json]
```

## `sessions save`

Save all or selected sessions to an absolute `.saz` path. Overwriting requires `--overwrite` and confirmation.

```powershell
& $cliPath sessions save <absolute.saz> [--ids <id...>] [--overwrite] [--yes] [--json]
```

## `sessions load`

Load sessions from an existing `.saz` archive.

```powershell
& $cliPath sessions load <absolute.saz> [--json]
```

## `sessions replay`

Queue a captured request for replay in Fiddler.

```powershell
& $cliPath sessions replay <session-id> [--unconditional] [--wait] [--timeout 1..60] [--json]
```

`--unconditional` strips conditional request headers. A wait timeout does not cancel an accepted replay.

## `sessions export`

Export one session as `curl` or `raw-http`, or a filtered set as `har`.

```powershell
& $cliPath sessions export [session-id] --format curl|raw-http|har --output <path|-> [filters] [--overwrite] [--yes]
```

`curl` and `raw-http` require `<session-id>`; `har` takes filters and an absolute `.har` path. `curl` uses `--globoff`, `--path-as-is`, and `--data-raw`, and rejects `CONNECT` requests, whitespace-only header values, and binary bodies (use `raw-http` instead).

## `request send`

Compose and send one HTTP or HTTPS request through Fiddler.

```powershell
& $cliPath request send <url> [-X METHOD] [-H "Name: value"] [--body text|--body-file path] [--wait] [--timeout 1..60] [--json]
```

Repeat `-H` to preserve header order. Bodies are capped at 4 MiB. `@`-prefixed values are treated as literal text.
