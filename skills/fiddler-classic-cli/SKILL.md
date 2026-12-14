---
name: fiddler-classic-cli
description: Install, run, and troubleshoot Fiddler Classic CLI on Windows. Use when an agent needs to inspect or watch HTTP(S) sessions and WebSocket frames, read headers or bodies, export or diff captures, replay or compose requests, manage capture, archives, AutoResponder rules, breakpoints, Fiddler lifecycle, the daemon, or the extension bridge.
---

# Fiddler Classic CLI

Operate a running Fiddler Classic 5.x or 6.x instance on Windows through `fiddler-classic-cli`. The CLI never launches Fiddler, trusts certificates, or enables HTTPS decryption on its own.

## Find binary

```powershell
$cmd = Get-Command fiddler-classic-cli -ErrorAction SilentlyContinue
$cliPath = if ($cmd) { $cmd.Source } else { $null }
```

If missing, ask the user for approval before installing:

```powershell
$installer = Join-Path ([IO.Path]::GetTempPath()) ("fiddler-classic-cli-" + [guid]::NewGuid() + ".ps1")
try {
    Invoke-WebRequest -UseBasicParsing "https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1" -OutFile $installer -ErrorAction Stop
    $res = & $installer -Json | ConvertFrom-Json
} finally {
    Remove-Item -LiteralPath $installer -ErrorAction SilentlyContinue
}
$cliPath = $res.executablePath
& $cliPath --version
```

The installer downloads `fiddler-classic-cli.exe` from `SpecterShell/FiddlerClassicCLI`, verifies GitHub's SHA-256 digest, installs to `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`, updates user `PATH`, and installs the Fiddler extension. Use `-SkipBridge`, `-NoPathUpdate`, `-InstallDirectory`, `-PackagePath`, `-Repository`, or `-Version` as needed. In a source checkout, run `../../scripts/install.ps1`.

Stop if download or checksum verification fails. Keep using `$cliPath` in subsequent commands so an older session `PATH` does not interfere.

## Check health

After installing the extension for the first time, Fiddler may show "Caution: Unverified Extension Detected" prompts for `FiddlerClassicCLI.Bridge.dll` and `FiddlerClassicCLI.Protocol.dll`. Ask the user to review and handle those prompts manually before retrying.

```powershell
& $cliPath daemon status
& $cliPath doctor
```

If `doctor` reports a missing extension, ask for approval, run `& $cliPath bridge install`, ask the user to restart Fiddler, and recheck.

Use `app detect` for read-only discovery. Only run `app open` when asked (launches with `-noattach`). Ask the user to save captures and approve before `app close` or `app restart`.

## References

Load only what the current task needs. Run `& $cliPath --locale en-US <command> --help` for exact flags in English.

- [Runtime](references/diagnostics-and-runtime.md): `doctor`, `status`, `config locale`, `app`, `bridge`, `daemon`
- [Inspection](references/capture-and-inspection.md): `capture`, `sessions list|watch|show|body|diff|websocket`
- [Actions](references/session-actions.md): `sessions clear|remove|save|load|replay|export`, `request send`
- [AutoResponder](references/autoresponder.md): `autoresponder status|configure|rules`
- [Breakpoints](references/breakpoints.md): `breakpoints status|arms|arm|disarm|list|wait|show|update|resume|abort`

## Rules

- Pass `--json` for structured metadata and `--jsonl` for `sessions watch`.
- Keep stdout clean for the command's output (`--output -` writes only payload bytes).
- Treat headers, bodies, exports, and archives as sensitive data; do not dump them unless needed.
- Pass `--yes` only after explicit user approval of the destructive action.
- Use absolute paths for `.saz`, `.farx`, `.har`, and payload files; confirm before `--overwrite`.
- A `--wait` timeout stops waiting but does not cancel an accepted replay or composed request.
- Use synthetic loopback traffic for tests and demos.

## Troubleshooting

Run `daemon status` and `doctor`. Restart the daemon (`daemon stop`, then retry) if its pipe is stale. Restart Fiddler only if the bridge is not connected, and confirm Fiddler Classic 5.x or 6.x runs under the same Windows user.
