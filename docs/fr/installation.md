# Installation

[English](../en/installation.md) | [简体中文](../zh-Hans/installation.md) | [繁體中文](../zh-Hant/installation.md) | [日本語](../ja/installation.md) | [한국어](../ko/installation.md) | [Deutsch](../de/installation.md) | **Français** | [Español](../es/installation.md) | [Português (Brasil)](../pt-BR/installation.md) | [Русский](../ru/installation.md) | [Italiano](../it/installation.md) | [Polski](../pl/installation.md) | [Türkçe](../tr/installation.md) | [Čeština](../cs/installation.md)

## Prérequis

- Windows x64
- Fiddler Classic 5.x ou 6.x
- Windows PowerShell 5.1 ou PowerShell 7+ (pour le script d'installation)

## Installation

Téléchargez et exécutez [install.ps1](../../scripts/install.ps1) :

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Pour inspecter le script avant de l'exécuter :

```powershell
Invoke-WebRequest https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 -OutFile install.ps1
Get-Content .\install.ps1
.\install.ps1
```

L'installeur effectue les étapes suivantes :

1. Télécharge `fiddler-classic-cli.exe` depuis la dernière version GitHub et vérifie son empreinte SHA-256.
2. Le place dans `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`.
3. Ajoute ce répertoire à votre `PATH` utilisateur.
4. Copie les deux assemblys d'extension Fiddler (`FiddlerClassicCLI.Bridge.dll` et `FiddlerClassicCLI.Protocol.dll`) dans `%USERPROFILE%\Documents\Fiddler2\Scripts`.
5. Installe la compétence d'agent `fiddler-classic-cli` avec le premier exécuteur disponible dans `PATH` (`pnpx`, `pnpm`, `npx` ou `corepack`). Si aucun n'est présent, cette étape est ignorée avec une note. Dans un terminal interactif, il lance la CLI `skills` en mode interactif ; avec `-Json` ou des E/S redirigées, il ajoute `--global --yes`.

Il ne lance pas Fiddler Classic, n'installe aucun service Windows et ne touche pas aux certificats.

Redémarrez Fiddler Classic après l'installation. Au premier lancement, Fiddler peut demander d'autoriser deux fichiers d'extension non vérifiés (`FiddlerClassicCLI.Bridge.dll` et `FiddlerClassicCLI.Protocol.dll`). Confirmez-les, puis vérifiez l'installation :

```powershell
# Vérifier l'installation et la connexion au pont
fiddler-classic-cli doctor

# Afficher l'état de capture et les sessions
fiddler-classic-cli status
```

## Options

Passez des paramètres à `install.ps1` pour choisir une version, un répertoire ou une sortie scriptable :

| Paramètre | Défaut | Description |
| --- | --- | --- |
| `-Version` | `latest` | Étiquette de version à télécharger (par exemple `v0.1.0`). |
| `-InstallDirectory` | `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` | Répertoire d'installation cible. |
| `-PackagePath` | aucun | Fichier `fiddler-classic-cli.exe` local, dossier de publication ou archive ZIP avec `SHA256SUMS` adjacent. |
| `-Repository` | `SpecterShell/FiddlerClassicCLI` | Dépôt GitHub `owner/name` source. |
| `-NoPathUpdate` | désactivé | Ne pas modifier le `PATH` utilisateur ni de session. |
| `-SkipBridge` | désactivé | Installer uniquement la CLI sans déployer l'extension Fiddler. |
| `-SkipSkills` | désactivé | Ne pas installer la compétence d'agent via `pnpx`, `pnpm`, `npx` ou `corepack`. |
| `-Json` | désactivé | Écrire un seul reçu JSON sur stdout. |
| `-Locale` | `system` | Langue de sortie de l'installation (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` ou `cs`). |

## Vérification

Vérifiez un exécutable téléchargé à l'aide des attestations de provenance GitHub avec GitHub CLI :

```powershell
gh attestation verify fiddler-classic-cli.exe --owner SpecterShell
```

Chaque version inclut également un fichier `SHA256SUMS` pour la vérification hors ligne des sommes de contrôle.

## Installation hors ligne

Placez l'archive ZIP de version et son fichier `SHA256SUMS` correspondant dans le même dossier, puis passez l'archive à `-PackagePath` :

```powershell
.\scripts\install.ps1 -PackagePath .\fiddler-classic-cli-win-x64.zip
```

Vous pouvez aussi faire pointer `-PackagePath` directement vers un fichier `fiddler-classic-cli.exe` fiable ou un dossier de compilation local.

## Mise à jour

Relancez `install.ps1` pour remplacer l'exécutable et actualiser l'extension Fiddler. Si Fiddler Classic est ouvert, arrêtez le démon (`fiddler-classic-cli daemon stop`) et redémarrez Fiddler après la mise à jour afin de charger les nouveaux fichiers d'extension.

## Désinstallation

1. Arrêtez le démon en arrière-plan s'il est actif :

   ```powershell
   fiddler-classic-cli daemon stop
   ```

2. Supprimez l'extension Fiddler :

   ```powershell
   fiddler-classic-cli bridge uninstall --yes
   ```

3. Redémarrez Fiddler Classic afin que l'extension ne soit plus chargée.
4. Supprimez `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` et retirez-le de votre `PATH` utilisateur.
5. Supprimez `%LOCALAPPDATA%\FiddlerClassicCLI` si vous souhaitez aussi effacer la configuration enregistrée, les jetons et la préférence de langue.

## Panneau Fiddler

Une fois chargée, l'extension ajoute un onglet `Fiddler Classic CLI` dans Fiddler Classic comprenant trois sous-onglets :

- `MCP` : configurer et activer l'écouteur MCP HTTP persistant, gérer les clients autorisés et inspecter ou déconnecter les connexions actives.
- `Tubes nommés` : inspecter l'état des tubes du pont et du démon.
- `Paramètres` : changer de langue (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`), configurer le démarrage et l'authentification MCP ainsi que la stratégie d'arrêt du démon, consulter les versions installées et ouvrir la documentation.

Consultez le [guide du panneau Fiddler](gui.md) pour les captures d'écran et la description détaillée des contrôles.

## Compilation

Compiler depuis les sources requiert le SDK .NET 10 et une installation locale de Fiddler Classic. Si Fiddler se trouve hors du chemin par défaut, ajoutez `-p:FiddlerInstallDir="C:\path\to\Fiddler"`.

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Installez la sortie de publication locale pour l'utilisateur actuel :

```powershell
./scripts/install-local.ps1
```

## Voir aussi

- [Présentation](./README.md)
- [Référence CLI](./cli.md)
- [Types de fonctionnalités](./feature-types.md)
