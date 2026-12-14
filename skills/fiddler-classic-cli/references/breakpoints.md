# Breakpoint commands

Armed breakpoints pause future matching traffic. Resume or abort paused sessions promptly.

## `breakpoints status`

Show active arms and paused sessions.

```powershell
& $cliPath breakpoints status [--json]
```

## `breakpoints arms`

List active arms and their IDs. Arms are one-shot unless created with `--persistent`.

```powershell
& $cliPath breakpoints arms [--json]
```

## `breakpoints arm`

Arm a future request or response pause (default hold 30s, range 1..300s).

```powershell
& $cliPath breakpoints arm request|response [filters] [--persistent] [--hold 1..300] [--json]
```

Status and content-type filters apply to `response` arms only.

## `breakpoints disarm`

Remove an arm without resuming already paused sessions.

```powershell
& $cliPath breakpoints disarm <arm-id> [--json]
```

## `breakpoints list`

List paused breakpoints, including manual pauses created in Fiddler.

```powershell
& $cliPath breakpoints list [--stage request|response] [--session-id ID] [--json]
```

## `breakpoints wait`

Wait for the next paused breakpoint after a sequence cursor.

```powershell
& $cliPath breakpoints wait [--after-sequence N] [--timeout 1..60] [--stage request|response] [--session-id ID] [--json]
```

## `breakpoints show`

Inspect metadata and exact headers for one paused session. Fetch its body with `sessions body`.

```powershell
& $cliPath breakpoints show <breakpoint-id> [--json]
```

## `breakpoints update`

Modify a paused request or response (fields must match the paused stage; body capped at 4 MiB).

```powershell
& $cliPath breakpoints update <breakpoint-id> [--method value] [--url value] [--status code] [--reason text] [-H "Name: value"] [--remove-header name] [--body text|--body-file path] [--json]
```

## `breakpoints resume`

Continue a paused session.

```powershell
& $cliPath breakpoints resume <breakpoint-id> [--json]
```

## `breakpoints abort`

Terminate a paused session after explicit user approval.

```powershell
& $cliPath breakpoints abort <breakpoint-id> [--yes] [--json]
```
