# Fiddler Classic CLI

[English](../../README.md) | [简体中文](../zh-Hans/README.md) | [繁體中文](../zh-Hant/README.md) | [日本語](../ja/README.md) | [한국어](../ko/README.md) | [Deutsch](../de/README.md) | **Français** | [Español](../es/README.md) | [Português (Brasil)](../pt-BR/README.md) | [Русский](../ru/README.md) | [Italiano](../it/README.md) | [Polski](../pl/README.md) | [Türkçe](../tr/README.md) | [Čeština](../cs/README.md)

Interface en ligne de commande et serveur MCP pour Fiddler Classic 5.x et 6.x sous Windows. Inspectez le trafic capturé, rejouez des requêtes, modifiez les règles AutoResponder et contrôlez les points d'arrêt depuis vos scripts ou agents IA.

Non affilié à Progress Telerik. Fiddler Classic reste le moteur de capture.

![Fiddler Classic avec Fiddler Classic CLI listant et inspectant une session capturée](../images/cli-sessions-preview.webp)

## Prérequis

- Windows x64
- Fiddler Classic 5.x ou 6.x

## Installation

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Ce script télécharge `fiddler-classic-cli.exe` depuis la dernière version GitHub, vérifie son empreinte SHA-256, l'installe dans `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`, met à jour votre `PATH` utilisateur, déploie l'extension Fiddler et installe la compétence d'agent lorsque `pnpx`, `pnpm`, `npx` ou `corepack` est disponible (ajoutez `-SkipSkills` pour l'ignorer). Consultez [install.ps1](../../scripts/install.ps1) avant exécution.

Redémarrez Fiddler Classic après l'installation. Au premier lancement, Fiddler peut demander de confirmer deux fichiers d'extension non vérifiés (`FiddlerClassicCLI.Bridge.dll` et `FiddlerClassicCLI.Protocol.dll`). Autorisez-les, puis vérifiez la connexion :

```powershell
# Vérifier l'installation de Fiddler, les fichiers d'extension et la connexion locale
fiddler-classic-cli doctor

# Afficher l'état de capture Fiddler et le nombre actuel de sessions
fiddler-classic-cli status
```

Consultez le guide d'[installation](./installation.md) pour les installations hors ligne, les chemins personnalisés et la vérification via `gh attestation verify`.

## Démarrage rapide

Capturer et inspecter le trafic :

```powershell
# Lancer Fiddler Classic sans attacher le proxy système
fiddler-classic-cli app open

# Attacher Fiddler Classic au proxy système Windows
fiddler-classic-cli capture start

# Lister les sessions capturées correspondant à un hôte
fiddler-classic-cli sessions list --host example.test

# Afficher les métadonnées et les en-têtes ordonnés de la session 1
fiddler-classic-cli sessions show 1

# Enregistrer le corps brut de réponse de la session 1 sur disque
fiddler-classic-cli sessions body 1 --direction response --output response.bin

# Détacher Fiddler Classic du proxy système Windows
fiddler-classic-cli capture stop
```

Filtrer les appels en erreur et observer le nouveau trafic :

```powershell
# Lister jusqu'à 20 sessions abandonnées ou HTTP 400+ pour un hôte
fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 20

# Résumer les comptes, tailles et durées sans lire les corps
fiddler-classic-cli sessions list --host api.example.test --summary

# Suivre les 5 prochaines sessions POST terminées en JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 5 --jsonl
```

Rejouer, comparer et exporter des sessions :

```powershell
# Rejouer la session 42 sans en-têtes conditionnels et attendre la fin
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Comparer métadonnées, en-têtes, durées et empreintes de corps de deux sessions
fiddler-classic-cli sessions diff 41 42

# Exporter la session 42 en commande cURL
fiddler-classic-cli sessions export 42 --format curl --output request.sh

# Exporter les sessions correspondantes en archive HAR 1.2
fiddler-classic-cli sessions export --format har --host api.example.test --output trace.har
```

Simuler un point de terminaison avec AutoResponder :

```powershell
# Ajouter une règle renvoyant HTTP 200 pour une URL exacte
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/health" "200" --comment "Stub local"

# Activer AutoResponder tout en laissant passer les requêtes non correspondantes
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough
```

Mettre en pause et modifier une requête en direct avec un point d'arrêt :

```powershell
# Armer un point d'arrêt de requête unique maintenu jusqu'à 60 secondes
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Attendre jusqu'à 30 secondes qu'une requête correspondante soit mise en pause
fiddler-classic-cli breakpoints wait --timeout 30

# Ajouter un en-tête et remplacer le corps du point d'arrêt en pause bp-1
fiddler-classic-cli breakpoints update bp-1 -H "X-Debug: 1" --body '{"override":true}'

# Reprendre le point d'arrêt en pause bp-1
fiddler-classic-cli breakpoints resume bp-1
```

D'autres exemples figurent dans la [référence CLI](./cli.md).

## Commandes

Exécutez `fiddler-classic-cli` ou n'importe quelle sous-commande sans argument pour afficher l'aide. Ajoutez `--json` pour une sortie structurée, ou `--locale <locale>` (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) pour changer la langue sur un appel.

```text
doctor | status
app detect|open|close|restart
capture start|stop
sessions list|watch|show|body|clear|remove|save|load|replay|export|diff|websocket
request send
autoresponder status|configure|rules
breakpoints status|arms|arm|disarm|list|wait|show|update|resume|abort
bridge install|uninstall
daemon start|status|stop|configure
mcp stdio|http|service|clients|connections
config token|locale
```

Comportement clé :

- `sessions list` renvoie 100 sessions par défaut (max 1 000), et `--summary` agrège comptes, tailles et durées sans lire les en-têtes ni les corps.
- `sessions show` affiche les métadonnées et les en-têtes dans leur ordre d'origine sans lire les corps.
- `sessions body` et `sessions websocket ... get` diffusent les octets bruts ; `--output -` écrit uniquement les octets utiles sur stdout.
- `sessions export` écrit au format `curl`, `raw-http` ou `har`.
- `app open` démarre Fiddler avec `-noattach` ; `app close` et `app restart` demandent une fermeture normale de la fenêtre après confirmation.
- Les commandes destructives demandent une confirmation (`--yes` en mode non interactif).

Consultez la [référence CLI](./cli.md) pour les options, filtres et codes de sortie.

## MCP

### Stdio

```json
{
  "mcpServers": {
    "fiddler-classic-cli": {
      "command": "C:\\path\\to\\fiddler-classic-cli.exe",
      "args": ["mcp", "stdio"]
    }
  }
}
```

### HTTP

Lancez un serveur de bouclage au premier plan (exige toujours un jeton bearer issu de `config token show`) :

```powershell
fiddler-classic-cli mcp http
```

Ou utilisez l'écouteur persistant géré par le démon (désactivé et limité au bouclage par défaut) :

```powershell
# Configurer l'écouteur MCP HTTP géré sur le port de bouclage 8877
fiddler-classic-cli mcp service configure --bind loopback --port 8877

# Démarrer l'écouteur MCP HTTP géré
fiddler-classic-cli mcp service enable

# Créer un identifiant client nommé et afficher son jeton bearer une seule fois
fiddler-classic-cli mcp clients authorize --name "Local agent"
```

### Outils

- Inspection : `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Actions : `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder : `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Points d'arrêt : `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

Les outils de contenu renvoient des blocs de 64 Kio séparément des métadonnées.

## Panneau Fiddler

L'extension ajoute un onglet `Fiddler Classic CLI` dans Fiddler Classic (`Tools -> Fiddler Classic CLI`) pour gérer l'écouteur MCP HTTP persistant, les clients autorisés, les connexions actives, les tubes nommés, la langue et la stratégie d'arrêt du démon.

![Onglet MCP du panneau Fiddler Classic CLI](../images/gui-mcp-tab.webp)

![Onglet Paramètres du panneau Fiddler Classic CLI](../images/gui-settings-tab.webp)

Consultez le [guide du panneau Fiddler](./gui.md) pour tous les contrôles des onglets `MCP`, `Tubes nommés` et `Paramètres`.

## Compétences

Une compétence d'agent se trouve dans [skills/fiddler-classic-cli](../../skills/fiddler-classic-cli/SKILL.md). `install.ps1` l'installe automatiquement lorsque `pnpx`, `pnpm`, `npx` ou `corepack` est présent dans `PATH` (ignorez avec `-SkipSkills`), ou installez-la directement :

```powershell
npx skills add SpecterShell/FiddlerClassicCLI --skill fiddler-classic-cli
```

## Sécurité

Le trafic capturé n'est jamais masqué ni modifié ; la sortie peut donc contenir mots de passe, cookies et jetons. Traitez stdout, les exports et les fichiers SAZ comme des données sensibles.

- L'IPC local et les jetons enregistrés sont restreints à l'utilisateur Windows actuel.
- Les liaisons MCP HTTP distantes et l'authentification anonyme `none` exigent une confirmation explicite.
- `capture start|stop` bascule uniquement le proxy système Windows et n'installe ni n'approuve jamais de certificats.

Consultez [SECURITY.md](./SECURITY.md) pour la politique de sécurité et [PRIVACY.md](./PRIVACY.md) pour la confidentialité.

## Documentation

- [Installation](./installation.md)
- [Panneau Fiddler](./gui.md)
- [Référence CLI](./cli.md)
- [Types de fonctionnalités](./feature-types.md)
- [Contribuer](./CONTRIBUTING.md)

## Compilation

Requiert le SDK .NET 10 et une installation locale de Fiddler Classic (`-p:FiddlerInstallDir="C:\path\to\Fiddler"` en dehors du chemin par défaut) :

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Installez la version locale avec `./scripts/install-local.ps1`.

## Licence

Copyright 2026 SpecterShell. [Apache License 2.0](../../LICENSE).
