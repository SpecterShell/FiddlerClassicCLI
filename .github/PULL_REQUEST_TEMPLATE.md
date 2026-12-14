## Summary

- What changed and why:
- Affected surfaces (CLI / MCP stdio / MCP HTTP / Bridge / Protocol / Scripts / Docs):

## Verification

- [ ] `dotnet build ./FiddlerClassicCLI.slnx` (0 warnings, 0 errors)
- [ ] `dotnet test ./FiddlerClassicCLI.slnx` (list pass/skip counts)
- [ ] Packaging / installer scripts run if packaging or scripts changed (`./scripts/package.ps1`, `./scripts/test-release-*.ps1`, `./scripts/test-single-file.ps1`, `./scripts/test-installer-localization.ps1`)
- [ ] Live opt-in Fiddler integration tests: state explicitly whether run (`FIDDLER_CLASSIC_*_INTEGRATION=1`) or **not run**

## Checklist (check items applicable to this change)

- [ ] Protocol DTOs, dispatcher, bridge client, CLI, MCP tools, and tool annotations are updated together (if public operations changed)
- [ ] English root docs (`README.md`, `CONTRIBUTING.md`, `PRIVACY.md`, `SECURITY.md`) and `docs/<locale>/` (including `feature-types.md`) are updated in parity across all 14 supported locales (if public behavior changed)
- [ ] Localized `.resx` / `Installer.psd1` catalogs under `locales/<locale>/` maintain parity across all 14 supported locales (if user-facing messages changed)
- [ ] No secrets, captured traffic, `.saz`/`.farx`/`.har` files, build artifacts, or Telerik/Fiddler binaries are included
- [ ] Third-party GitHub Actions remain pinned to full commit SHAs (if workflows changed)
