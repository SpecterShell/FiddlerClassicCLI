# Instalace

[English](../en/installation.md) | [简体中文](../zh-Hans/installation.md) | [繁體中文](../zh-Hant/installation.md) | [日本語](../ja/installation.md) | [한국어](../ko/installation.md) | [Deutsch](../de/installation.md) | [Français](../fr/installation.md) | [Español](../es/installation.md) | [Português (Brasil)](../pt-BR/installation.md) | [Русский](../ru/installation.md) | [Italiano](../it/installation.md) | [Polski](../pl/installation.md) | [Türkçe](../tr/installation.md) | **Čeština**

[Přehled](./README.md) | [Panel ve Fiddleru](./gui.md) | [Přehled CLI](./cli.md) | [Typy funkcí](./feature-types.md)

## Požadavky

- Windows x64
- Fiddler Classic 5.x nebo 6.x
- Windows PowerShell 5.1 nebo PowerShell 7+ (pro instalační skript)

## Instalace

Stáhněte a spusťte [install.ps1](../../scripts/install.ps1):

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Kontrola skriptu před spuštěním:

```powershell
Invoke-WebRequest https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 -OutFile install.ps1
Get-Content .\install.ps1
.\install.ps1
```

Instalační skript:

1. Stáhne `fiddler-classic-cli.exe` z nejnovějšího vydání na GitHubu a ověří jeho kontrolní součet SHA-256.
2. Umístí jej do `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`.
3. Přidá tento adresář do uživatelské proměnné `PATH`.
4. Zkopíruje dvě sestavení rozšíření Fiddleru (`FiddlerClassicCLI.Bridge.dll` a `FiddlerClassicCLI.Protocol.dll`) do `%USERPROFILE%\Documents\Fiddler2\Scripts`.
5. Nainstaluje dovednost agenta `fiddler-classic-cli` pomocí prvního dostupného spouštěče v `PATH` (`pnpx`, `pnpm`, `npx` nebo `corepack`). Pokud žádný není nainstalován, krok s poznámkou přeskočí. V interaktivním terminálu spustí `skills` CLI interaktivně; s parametrem `-Json` nebo přesměrovaným I/O předá `--global --yes`.

Nespouští Fiddler Classic, neinstaluje služby Windows ani nezasahuje do certifikátů.

Po instalaci restartujte Fiddler Classic. Při prvním spuštění může Fiddler požádat o povolení dvou neověřených souborů rozšíření (`FiddlerClassicCLI.Bridge.dll` a `FiddlerClassicCLI.Protocol.dll`). Potvrďte je a ověřte instalaci:

```powershell
# Zkontrolovat instalaci Fiddleru, most a připojení
fiddler-classic-cli doctor

# Zobrazit aktuální stav zachytávání a počty relací
fiddler-classic-cli status
```

## Parametry

Předejte skriptu `install.ps1` parametry, pokud potřebujete konkrétní verzi, adresář nebo skriptovatelný výstup:

| Parametr | Výchozí | Popis |
| --- | --- | --- |
| `-Version` | `latest` | Značka vydání ke stažení (například `v0.1.0`). |
| `-InstallDirectory` | `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` | Cílový instalační adresář. |
| `-PackagePath` | žádná | Místní `fiddler-classic-cli.exe`, adresář publikace nebo ZIP vydání se sousedním souborem `SHA256SUMS`. |
| `-Repository` | `SpecterShell/FiddlerClassicCLI` | Repozitář GitHub `owner/name` pro stažení. |
| `-NoPathUpdate` | vypnuto | Přeskočí aktualizaci uživatelské a relační proměnné `PATH`. |
| `-SkipBridge` | vypnuto | Nainstaluje pouze CLI bez nasazení rozšíření Fiddleru. |
| `-SkipSkills` | vypnuto | Přeskočí instalaci dovednosti agenta pomocí `pnpx`, `pnpm`, `npx` nebo `corepack`. |
| `-Json` | vypnuto | Zapíše na stdout jediný záznam JSON. |
| `-Locale` | `system` | Jazyk výstupu instalačního běhu (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`). |

## Ověření

Ověřte stažený spustitelný soubor vůči atestacím původu sestavení na GitHubu pomocí GitHub CLI:

```powershell
gh attestation verify fiddler-classic-cli.exe --owner SpecterShell
```

Každé vydání obsahuje také soubor `SHA256SUMS` pro offline kontrolu součtů.

## Offline instalace

Umístěte ZIP vydání a odpovídající soubor `SHA256SUMS` do stejného adresáře a poté ZIP předejte parametru `-PackagePath`:

```powershell
.\scripts\install.ps1 -PackagePath .\fiddler-classic-cli-win-x64.zip
```

Parametr `-PackagePath` lze nasměrovat také přímo na důvěryhodný soubor `fiddler-classic-cli.exe` nebo místní adresář sestavení.

## Aktualizace

Spusťte `install.ps1` znovu pro nahrazení spustitelného souboru a obnovení rozšíření Fiddleru. Pokud Fiddler Classic běží, zastavte démona (`fiddler-classic-cli daemon stop`) a po aktualizaci Fiddler restartujte, aby načetl nové soubory rozšíření.

## Odinstalace

1. Zastavte démona na pozadí, pokud běží:

   ```powershell
   fiddler-classic-cli daemon stop
   ```

2. Odeberte rozšíření Fiddleru:

   ```powershell
   fiddler-classic-cli bridge uninstall --yes
   ```

3. Restartujte Fiddler Classic, aby se rozšíření již nenačítalo.
4. Smažte `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` a odeberte jej z uživatelské proměnné `PATH`.
5. Smažte `%LOCALAPPDATA%\FiddlerClassicCLI`, pokud chcete odstranit také uloženou konfiguraci, tokeny a předvolbu jazyka.

## Panel ve Fiddleru

Po načtení přidá rozšíření do Fiddler Classic kartu `Fiddler Classic CLI` se třemi podkartami:

- `MCP`: konfigurace a přepínání trvalého posluchače MCP HTTP, správa autorizovaných klientů a kontrola nebo odpojení aktivních připojení.
- `Pojmenované roury`: kontrola stavu rour mostu a démona.
- `Nastavení`: přepínání jazyka (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`), nastavení spuštění a ověřování MCP a zásady vypnutí démona, přehled nainstalovaných verzí a odkaz na dokumentaci.

Snímky obrazovky a podrobný popis ovládacích prvků najdete v [průvodci panelem ve Fiddleru](gui.md).

## Sestavení

Sestavení ze zdrojových kódů vyžaduje .NET 10 SDK a místní instalaci Fiddler Classic. Pokud je Fiddler nainstalován mimo výchozí cestu, předejte `-p:FiddlerInstallDir="C:\path\to\Fiddler"`.

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Instalace místního publikovaného výstupu pro aktuálního uživatele:

```powershell
./scripts/install-local.ps1
```
