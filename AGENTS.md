# Fiddler Classic CLI Contributor Guide

Repository-wide engineering invariants for the CLI, MCP server, protocol, and Fiddler Classic extension. Packaging checks are enforced in `DistributionAssetsTests` and `scripts/verify-release.ps1`.

## Scope and Safety

- Target Windows x64 and Fiddler Classic 5.x/6.x only (never Fiddler Everywhere, 4.x, or non-Windows capture engines). Do not redistribute `Fiddler.exe` or Telerik binaries.
- Never auto-launch Fiddler, install Windows services/MSIs, or generate/install/trust certificates. Only explicit `app open`/`app restart` may launch Fiddler (using `-noattach`); close/restart must verify owner/session, require confirmation, and request normal window shutdown without force-killing or dismissing native dialogs.
- Captured traffic is evidence: never silently redact, decompress, decode, normalize, reorder, or re-encode headers, bodies, or WebSocket bytes. Preserve header order and duplicate header values (never collapse headers into a dictionary).
- Never write captured credentials, cookies, tokens, bodies, bearer tokens, SAZ, or FARX contents to diagnostics or test logs.
- Keep pipes, tokens, config directories, and bridge deployment scoped to the current Windows user. Keep destructive operations and remote/anonymous MCP HTTP enablement explicitly confirmed (`--yes` in CLI, confirmation argument in MCP).

## Architecture and Native Delegation

- `FiddlerClassicCLI.Protocol` (`net48;net10.0`): wire DTOs, constants, error codes, strict UTF-8 length-prefixed framing, pipe names, and shared validation. Never put live Fiddler objects, streams, or unbounded payloads in DTOs.
- `FiddlerClassicCLI.Bridge` (`net48`, zero extra runtime DLLs in `Fiddler2\Scripts`): thin automation bridge and sole Fiddler API consumer. Marshal all Fiddler UI, session, AutoResponder, and breakpoint access through `FiddlerThread.Invoke`; snapshot transport-safe values before leaving the UI thread; keep pipe I/O off the UI thread and copy only requested byte ranges. Isolate any reflection against Fiddler internals with stable errors.
- `FiddlerClassicCLI.Host` (`net10.0`, single-file `win-x64` EXE): CLI, daemon, MCP stdio/HTTP, installer, config, auth, and exports. Access Fiddler traffic only via `IBridgeClient` (except Windows-API `app` lifecycle). Share service logic across CLI and MCP; preserve cancellation/timeouts end to end.
- Delegate native Fiddler behaviors (`Native` / `Native adapter`) to Fiddler APIs; never reimplement Fiddler's rule engine, breakpoint engine, replay algorithm, archive format, or proxy behavior. Classify every public capability in `docs/<locale>/feature-types.md`.

## Contracts, Changes, and Style

- Pre-release: when an interface changes, update all callers, CLI, MCP, tests, and docs (`README.md`, `CONTRIBUTING.md`, `PRIVACY.md`, `SECURITY.md`, `docs/<locale>/`) together and remove superseded aliases/fields/migration text. Increment the bridge or daemon protocol version on breaking wire changes (`protocol_mismatch`).
- Use stable `ErrorCodes` mapped to documented CLI exit codes and structured MCP errors. Reserve stdout for the declared stream (`mcp stdio` JSON-RPC, `--output -` raw bytes, `--json` JSON); send diagnostics to stderr. Return payloads separately from routine metadata (64 KiB MCP chunks; request-ID bounds for session pagination).
- Keep code, comments, identifiers, scripts, skills, MCP descriptions, JSON errors, and `AGENTS.md` in English; maintain parity across all 14 supported locales (`en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) in English root docs (`README.md`, `CONTRIBUTING.md`, `PRIVACY.md`, `SECURITY.md`), `docs/<locale>/`, and `locales/<locale>/`. Add XML docs on non-trivial methods/constructors documenting ownership, threading, and constraints.

## Build, Verification, and Hygiene

- Entry points (`-p:FiddlerInstallDir="C:\path\to\Fiddler"` if installed elsewhere):
  `dotnet build ./FiddlerClassicCLI.slnx` | `dotnet test --solution ./FiddlerClassicCLI.slnx` | `./scripts/build.ps1` | `./scripts/package.ps1`
- Use synthetic loopback traffic and fake named-pipe peers in unit tests. Live Fiddler tests (`FIDDLER_CLASSIC_INTEGRATION=1`, `*_AUTOMATION_*`, `*_DESTRUCTIVE_*`, `*_PROXY_*`) are opt-in and must restore original Fiddler state in `finally`. Never enable destructive/automation/proxy integration tests implicitly.
- Inspect `git status` before and after edits; preserve unrelated user changes. Report the exact verification performed, explicitly noting any live/state-changing tests not run.
