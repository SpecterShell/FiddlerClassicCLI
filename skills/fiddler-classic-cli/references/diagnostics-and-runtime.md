# Runtime commands

Use `$cliPath` from `SKILL.md`. Add `--json` for structured output.

## `doctor`

Check Fiddler, extension, daemon, and config health.

```powershell
& $cliPath doctor [--output <absolute.json>] [--json]
```

With `--output`, writes a new metadata-only JSON report (no traffic, tokens, or local paths) without starting the daemon. Refuses to overwrite existing files.

## `status`

Show Fiddler, bridge, proxy, and session counts without starting Fiddler.

```powershell
& $cliPath status [--json]
```

## `config locale`

Read or save language preference (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) without starting the daemon.

```powershell
& $cliPath config locale show [--json]
& $cliPath config locale set <system|en|zh-Hans|zh-Hant|ja|ko|de|fr|es|pt-BR|ru|it|pl|tr|cs> [--json]
```

## `app`

Manage the Fiddler Classic process explicitly.

```powershell
& $cliPath app detect [--path PATH] [--json]
& $cliPath app open [--path PATH] [--json]
& $cliPath app close [--pid PID] [--timeout 1..60] [--yes] [--json]
& $cliPath app restart [--pid PID | --path PATH] [--timeout 1..60] [--yes] [--json]
```

`app detect` exits 3 if Fiddler is not found. `app open` launches with `-noattach`. `app close` and `app restart` request a normal window close and never force-kill Fiddler or dismiss dialogs. Ask the user to save captures first.

## `bridge`

Install or remove the current-user Fiddler extension.

```powershell
& $cliPath bridge install [--json]
& $cliPath bridge uninstall [--yes] [--json]
```

Restart Fiddler after installing or updating.

## `daemon`

Manage the background CLI daemon.

```powershell
& $cliPath daemon start [--json]
& $cliPath daemon status [--json]
& $cliPath daemon stop [--json]
& $cliPath daemon configure [--shutdown never|idle] [--idle-minutes 1..10080] [--json]
```

`daemon status` exits 4 when stopped without starting it. `daemon configure` defaults to `never`; `idle` defaults to 30 minutes.
