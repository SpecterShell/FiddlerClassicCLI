# AutoResponder commands

Rules use native Fiddler match expressions and actions. Run `autoresponder rules list` first because rule order controls evaluation.

## `autoresponder status`

Show AutoResponder switches and rule counts.

```powershell
& $cliPath autoresponder status [--json]
```

## `autoresponder configure`

Change one or more AutoResponder switches.

```powershell
& $cliPath autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency] [--json]
```

## `autoresponder rules list`

List rules in evaluation order with their current runtime IDs.

```powershell
& $cliPath autoresponder rules list [--json]
```

## `autoresponder rules add`

Append a native match/action rule.

```powershell
& $cliPath autoresponder rules add <match> <action> [--disabled] [--comment text] [--disable-on-match] [--latency-ms N] [--json]
```

## `autoresponder rules update`

Update selected fields on one rule.

```powershell
& $cliPath autoresponder rules update <rule-id> [--match value] [--action value] [--enable|--disable] [--comment text|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N] [--json]
```

## `autoresponder rules move`

Move a rule to a zero-based index in evaluation order.

```powershell
& $cliPath autoresponder rules move <rule-id> <index> [--json]
```

## `autoresponder rules remove`

Delete one rule after user approval.

```powershell
& $cliPath autoresponder rules remove <rule-id> [--yes] [--json]
```

## `autoresponder rules clear`

Delete all AutoResponder rules after user approval. Save a `.farx` backup first if needed.

```powershell
& $cliPath autoresponder rules clear [--yes] [--json]
```

## `autoresponder rules save`

Save loaded rules to an absolute `.farx` path. Overwriting requires `--overwrite` and confirmation.

```powershell
& $cliPath autoresponder rules save <absolute.farx> [--overwrite] [--yes] [--json]
```

## `autoresponder rules load`

Import rules from an existing `.farx` file, or replace all current rules with `--replace` (requires confirmation).

```powershell
& $cliPath autoresponder rules load <absolute.farx> [--replace] [--yes] [--json]
```
