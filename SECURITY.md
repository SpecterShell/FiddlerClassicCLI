# Security policy

**English** | [简体中文](docs/zh-Hans/SECURITY.md) | [繁體中文](docs/zh-Hant/SECURITY.md) | [日本語](docs/ja/SECURITY.md) | [한국어](docs/ko/SECURITY.md) | [Deutsch](docs/de/SECURITY.md) | [Français](docs/fr/SECURITY.md) | [Español](docs/es/SECURITY.md) | [Português (Brasil)](docs/pt-BR/SECURITY.md) | [Русский](docs/ru/SECURITY.md) | [Italiano](docs/it/SECURITY.md) | [Polski](docs/pl/SECURITY.md) | [Türkçe](docs/tr/SECURITY.md) | [Čeština](docs/cs/SECURITY.md)

## Reporting

Report security issues privately through [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new).

Do not open public issues for suspected vulnerabilities, and never attach real captured traffic, tokens, cookies, or SAZ/FARX files. Include a minimal reproduction using synthetic data.

## Scope

Security fixes target the latest release of Fiddler Classic CLI on Windows x64 with Fiddler Classic 5.x and 6.x.

Fiddler Classic, its extension, the CLI, and the background daemon run with the privileges of the current Windows user. Local IPC channels, saved config, and stored tokens are restricted to that user, and named client tokens are stored only as SHA-256 hashes. Another process running as the same Windows user can access the same files and local endpoints; this project does not sandbox same-user malware.

## Captured data

Fiddler sessions often contain passwords, cookies, API keys, and personal data. Fiddler Classic CLI returns captured headers, bodies, and WebSocket frames as-is without redacting or modifying them.

- Treat terminal output, MCP transcripts, exports (`curl`, `raw-http`, `har`), and SAZ/FARX files as sensitive data.
- `sessions list --summary` omits headers and bodies, but still includes hostnames and counts.
- `doctor --output` writes a metadata-only report (versions, capabilities, listener state, and fixed error messages) without traffic, tokens, client names, LAN IPs, or local paths. Review it before sharing.

## MCP HTTP

Two HTTP listeners exist:

- `mcp http` (foreground): always loopback-only and always requires a bearer token.
- `mcp service` (daemon-managed): disabled and loopback-only by default, with `--authentication non-loopback`.

Authentication modes for `mcp service`:

| Mode | Behavior |
| --- | --- |
| `required` | Every request must include a valid bearer token. |
| `non-loopback` | Default. Skips bearer checks only when both local and remote socket IPs are loopback. |
| `none` | Skips bearer checks for all reachable clients. Requires confirmation. |

Key rules:

- `Host`, `Forwarded`, and `X-Forwarded-For` headers never grant the `non-loopback` exemption; requests to a LAN IP require a token even from the same machine.
- Under `non-loopback` or `none`, other Windows accounts on the same machine and local reverse proxies connecting over loopback can reach the listener with full MCP access. Use `required` on shared machines or behind local relays.
- Remote bindings (`all` or non-loopback `selected` addresses) use plain HTTP and require explicit confirmation. Anyone on the network path can read traffic and reuse bearer tokens.
- Both HTTP listeners reject every request with a browser `Origin` header (HTTP 403), even with valid credentials. Anonymous requests also require a `Host` header matching the receiving socket address and port (or `localhost` on loopback) to block DNS rebinding.
- Stop `mcp service` before changing its bind mode, port, or authentication mode. Revoking a client token rejects new requests immediately and disconnects active managed HTTP connections for that client.
- Client metadata (`clientInfo` and capabilities) is untrusted and never grants authorization.

## Local access

- `capture start` and `capture stop` only attach or detach Fiddler Classic as the Windows system proxy. Stopping capture does not block clients routed directly to the Fiddler proxy port.
- This project never generates, installs, or trusts TLS certificates, and never edits Windows Firewall rules or network routes. HTTPS decryption is configured solely in Fiddler Classic.
- `scripts/install.ps1` verifies the GitHub SHA-256 asset digest before running `fiddler-classic-cli.exe` (and requires a matching `SHA256SUMS` entry for local ZIP installs). Unless `-SkipSkills` is set, it invokes the first available `pnpx`, `pnpm`, `npx`, or `corepack` on `PATH` to install the agent skill. Only run releases and scripts from sources you trust.

## Traffic changes

- AutoResponder rules are passed straight to Fiddler Classic. Native actions can redirect, delay, drop, synthesize responses, or read files accessible to the current Windows user. Review agent-proposed rules before enabling them.
- Breakpoints pause and edit live requests or responses before forwarding. Managed arms are one-shot by default and release paused traffic after a bounded hold timeout; manual pauses set in Fiddler have no bridge timeout.
- Destructive operations (`app close|restart`, clearing sessions or rules, deleting rules, overwriting SAZ/FARX/exports, aborting breakpoints, revoking tokens, disconnecting clients, and enabling remote or unauthenticated HTTP) require explicit confirmation (`--yes` in CLI or the confirmation argument in MCP).
- `app close` and `app restart` check current-user process ownership, request a normal window close, and never force-kill Fiddler or dismiss native dialogs.
- `daemon stop` and idle daemon shutdown do not revoke tokens or disable saved HTTP startup policies; disable the managed service or revoke credentials to end access.
