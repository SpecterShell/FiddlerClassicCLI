# Inspection commands

Start with summaries, then inspect headers, and fetch bodies only when needed.

## `capture`

Attach or detach Fiddler as the Windows system proxy without changing certificate trust or HTTPS decryption.

```powershell
& $cliPath capture start [--json]
& $cliPath capture stop [--json]
```

Explicitly proxied traffic can still reach Fiddler while detached.

## `sessions list`

List or summarize captured sessions (default 100, max 1,000).

```powershell
& $cliPath sessions list [filters] [--limit 1..1000] [--oldest-first] [--summary] [--json]
```

`--summary` accepts metadata filters only and aggregates counts, body sizes, and timings across the returned page.

## `sessions watch`

Stream newly completed sessions matching filters until timeout or count.

```powershell
& $cliPath sessions watch [filters] [--after-id ID] [--timeout 1..60] [--count N] [--jsonl]
```

Without `--after-id`, watches sessions completed after the current latest ID.

## `sessions show`

Print metadata and headers in original order without reading bodies.

```powershell
& $cliPath sessions show <session-id> [--json]
```

## `sessions body`

Stream raw request or response bytes without decoding or redaction.

```powershell
& $cliPath sessions body <session-id> --direction request|response --output <path|->
```

With `--output -`, stdout receives only raw body bytes.

## `sessions diff`

Compare metadata, ordered headers, duration, and body SHA-256 hashes without printing bodies.

```powershell
& $cliPath sessions diff <left-id> <right-id> [--json]
```

## `sessions websocket`

List WebSocket frame metadata, then stream one frame payload by message ID.

```powershell
& $cliPath sessions websocket <session-id> list [--offset N] [--limit 1..1000] [--json]
& $cliPath sessions websocket <session-id> get <message-id> [--offset N] --output <path|-> [--json]
```

File output with `--json` prints metadata only and omits payload bytes.
