# Avis de confidentialité

[English](../../PRIVACY.md) | [简体中文](../zh-Hans/PRIVACY.md) | [繁體中文](../zh-Hant/PRIVACY.md) | [日本語](../ja/PRIVACY.md) | [한국어](../ko/PRIVACY.md) | [Deutsch](../de/PRIVACY.md) | **Français** | [Español](../es/PRIVACY.md) | [Português (Brasil)](../pt-BR/PRIVACY.md) | [Русский](../ru/PRIVACY.md) | [Italiano](../it/PRIVACY.md) | [Polski](../pl/PRIVACY.md) | [Türkçe](../tr/PRIVACY.md) | [Čeština](../cs/PRIVACY.md)

## Télémétrie

Fiddler Classic CLI ne collecte aucune télémétrie, analyse, statistique d'utilisation ni rapport de plantage.

## Données locales

Tous les fichiers écrits par Fiddler Classic CLI restent sur votre machine dans le profil de l'utilisateur Windows actuel :

| Chemin | Contenu |
| --- | --- |
| `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` | Paramètres MCP HTTP, jeton bearer par défaut, empreintes SHA-256 des jetons clients nommés, stratégie d'arrêt du démon et préférence de langue enregistrée (`Locale` : `system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` ou `cs`). |
| `%LOCALAPPDATA%\FiddlerClassicCLI\bridge-host.json` | Chemin et version de la CLI installée utilisés par le panneau Fiddler. |
| `%LOCALAPPDATA%\Programs\FiddlerClassicCLI\` | Exécutable `fiddler-classic-cli.exe` installé. |
| `%USERPROFILE%\Documents\Fiddler2\Scripts\` | Fichiers `FiddlerClassicCLI.Bridge.dll` et `FiddlerClassicCLI.Protocol.dll` déployés. |

Les exports (`sessions export`, `sessions body`, `sessions websocket ... get`), archives (`sessions save`), sauvegardes de règles (`autoresponder rules save`) et rapports de diagnostic (`doctor --output`) sont écrits uniquement aux chemins que vous indiquez explicitement.

## Trafic capturé

Les sessions capturées restent dans Fiddler Classic tant que vous ne les inspectez, exportez ou enregistrez pas.

- Fiddler Classic CLI ne masque ni n'altère jamais les en-têtes, corps, cookies, jetons ou trames WebSocket capturés.
- Le démon d'arrière-plan conserve uniquement en mémoire des métadonnées minimales sur les connexions actives et ne persiste jamais d'URL, en-têtes, jetons ou corps capturés.
- Lorsque vous connectez un client MCP (tel qu'un agent IA de développement), toute métadonnée de session, en-tête ou bloc de données renvoyé par les outils MCP est partagé avec ce client et le fournisseur de modèle ou service qu'il utilise.

## Appels réseau

Fiddler Classic CLI n'effectue aucune requête réseau en arrière-plan de sa propre initiative. Des connexions externes n'ont lieu que dans ces cas :

- L'exécution de `scripts/install.ps1` télécharge `fiddler-classic-cli.exe` (ainsi que les textes localisés de l'installeur en mode autonome) depuis GitHub. Sans `-SkipSkills`, il exécute aussi `pnpx`, `pnpm`, `npx` ou `corepack` pour appeler la CLI tierce `skills`, qui contacte npm et GitHub selon sa propre politique de confidentialité.
- L'exécution de `request send` ou `sessions replay` envoie du trafic via Fiddler Classic vers les URL cibles que vous choisissez.
- L'activation de liaisons `mcp service` distantes expose un écouteur HTTP sur les interfaces que vous configurez.
- Fiddler Classic est un produit Progress Telerik distinct doté de sa propre politique de confidentialité et de ses propres vérifications de mise à jour.

## Diagnostics

`doctor --output` écrit un fichier JSON contenant uniquement des métadonnées (versions, capacités, état de l'écouteur et messages d'erreur fixes). Il exclut le trafic capturé, les jetons, les noms de clients, les adresses LAN, les chemins locaux et le texte brut des exceptions. Vérifiez le fichier avant de le partager publiquement.

## Suppression des données

1. Arrêtez le démon (`fiddler-classic-cli daemon stop`) et désinstallez l'extension (`fiddler-classic-cli bridge uninstall --yes`).
2. Supprimez `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` et `%LOCALAPPDATA%\FiddlerClassicCLI`.
3. Supprimez tous les fichiers `.saz`, `.farx`, exports ou diagnostics que vous avez enregistrés.

## Contact

Pour toute question liée à la confidentialité ou à la sécurité, ouvrez une [issue GitHub](https://github.com/SpecterShell/FiddlerClassicCLI/issues) ou utilisez [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new) pour les signalements sensibles.
