# Feature types

**English** | [简体中文](../zh-Hans/feature-types.md) | [繁體中文](../zh-Hant/feature-types.md) | [日本語](../ja/feature-types.md) | [한국어](../ko/feature-types.md) | [Deutsch](../de/feature-types.md) | [Français](../fr/feature-types.md) | [Español](../es/feature-types.md) | [Português (Brasil)](../pt-BR/feature-types.md) | [Русский](../ru/feature-types.md) | [Italiano](../it/feature-types.md) | [Polski](../pl/feature-types.md) | [Türkçe](../tr/feature-types.md) | [Čeština](../cs/feature-types.md)

Every public capability in Fiddler Classic CLI is classified by how much of its behavior comes from Fiddler Classic itself versus host-side code.

## Types

| Type | Meaning |
| --- | --- |
| `Native` | Calls Fiddler Classic directly and leaves matching, rules, replay, archiving, or proxy behavior to Fiddler. |
| `Native adapter` | Wraps a Fiddler Classic feature with stable IDs, chunked reads, timeouts, or structured output without replacing the underlying engine. |
| `Custom` | Implements read-only analysis or export formatting over raw data captured by Fiddler Classic. |
| `Hybrid` | Combines a native Fiddler hook or action with host-side orchestration, filtering, or bounded waiting. |
| `Host` | Runs outside Fiddler Classic (CLI, daemon, MCP servers, installer, configuration, or process control). |

## Matrix

| Area | Type | Notes |
| --- | --- | --- |
| Proxy capture (`capture start`, `capture stop`) | `Native` | Toggles Fiddler Classic system proxy attachment directly. |
| SAZ archives (`sessions save`, `sessions load`) | `Native` | Uses Fiddler Classic SAZ read/write support. |
| Request replay and send (`sessions replay`, `request send`) | `Native` | Queues requests through Fiddler Classic; `--wait` adds bounded waiting (`Hybrid`). |
| AutoResponder rules and `.farx` files | `Native adapter` | Delegates rule evaluation and `.farx` I/O to Fiddler Classic while exposing stable rule IDs. |
| Breakpoints (`breakpoints *`) | `Hybrid` | Uses Fiddler Classic request/response hooks with bounded hold timeouts, arm filters, and remote mutation. |
| Session listing, details, raw bodies, WebSockets | `Native adapter` | Snapshots Fiddler session state with bounded pages and chunked raw-byte reads. |
| Session watch (`sessions watch`, `wait_for_network_request`) | `Hybrid` | Waits on Fiddler session completion events with filter matching and timeouts. |
| Session summary, diff, and exports (`curl`, `raw-http`, `har`) | `Custom` | Computes aggregates, diffs, and export files from unmodified captured evidence. |
| Fiddler app control (`app detect`, `open`, `close`, `restart`) | `Host` | Inspects, launches (`-noattach`), and politely closes current-user Fiddler processes. |
| Bridge install, daemon, MCP stdio/HTTP, config, `doctor` | `Host` | Manages local extension files, daemon lifecycle, MCP transports, tokens, locale, and diagnostics. |
| Fiddler panel (`MCP`, `Named pipes`, `Settings`) | `Hybrid` | Hosted inside Fiddler Classic and talks to the local daemon for status and settings. |

## Live tests

Default `dotnet test` runs without launching or modifying Fiddler Classic. Live Fiddler integration tests are opt-in through environment variables and restore original state after running:

| Environment variable | Scope |
| --- | --- |
| `FIDDLER_CLASSIC_INTEGRATION=1` | Read-only checks against a running Fiddler Classic instance. |
| `FIDDLER_CLASSIC_AUTOMATION_INTEGRATION=1` | Live replay, send, AutoResponder, and breakpoint tests. |
| `FIDDLER_CLASSIC_DESTRUCTIVE_INTEGRATION=1` | Live session clear and remove tests. |
| `FIDDLER_CLASSIC_PROXY_INTEGRATION=1` | Live system proxy toggle tests. |
| `FIDDLER_CLASSIC_PIPE_NAME` | Optional pipe name override for isolated testing. |
