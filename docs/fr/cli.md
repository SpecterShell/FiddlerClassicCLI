# Référence CLI

[English](../en/cli.md) | [简体中文](../zh-Hans/cli.md) | [繁體中文](../zh-Hant/cli.md) | [日本語](../ja/cli.md) | [한국어](../ko/cli.md) | [Deutsch](../de/cli.md) | **Français** | [Español](../es/cli.md) | [Português (Brasil)](../pt-BR/cli.md) | [Русский](../ru/cli.md) | [Italiano](../it/cli.md) | [Polski](../pl/cli.md) | [Türkçe](../tr/cli.md) | [Čeština](../cs/cli.md)

## Bases

Exécutez `fiddler-classic-cli` ou n'importe quelle sous-commande sans argument pour afficher l'aide. Passez `--version` pour obtenir la version installée.

Options globales valables pour toutes les commandes :

- `--json` : écrire du JSON structuré sur stdout (les erreurs restent en JSON anglais).
- `--locale <locale>` : remplacer la langue d'affichage pour une commande (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`).

Flux de sortie :

- stdout contient uniquement la sortie déclarée (tableaux lisibles, `--json`, octets bruts avec `--output -` ou `mcp stdio`).
- stderr contient les erreurs et diagnostics.
- Les arguments préfixés par `@` restent littéraux (les fichiers de réponse sont désactivés).
- Les commandes destructives demandent une confirmation ; passez `--yes` (`-y`) dans les scripts.
- Une sortie stdout redirigée ou `NO_COLOR` affiche des tableaux ASCII simples ; les terminaux étroits basculent en fiches verticales empilées.

## Langue

Configurez la langue d'affichage (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` ou `cs`) enregistrée dans le champ `Locale` de `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` pour la CLI et le panneau Fiddler.

```powershell
# Afficher la langue enregistrée et la langue active
fiddler-classic-cli config locale show

# Enregistrer le français comme langue par défaut
fiddler-classic-cli config locale set fr

# Remplacer la langue d'affichage pour une seule commande
fiddler-classic-cli status --locale en
```

## Diagnostics

Inspectez l'installation locale de Fiddler Classic, l'état de la connexion et le statut de capture.

```powershell
# Exécuter toutes les vérifications locales d'environnement et de connexion
fiddler-classic-cli doctor

# Écrire un rapport de diagnostic sans trafic ni jetons (métadonnées uniquement)
fiddler-classic-cli doctor --output report.json

# Afficher l'état de capture en direct, le port proxy et le nombre de sessions
fiddler-classic-cli status
```

## Application Fiddler

Gérez les processus Fiddler Classic de l'utilisateur actuel sans arrêt forcé ni fermeture des boîtes de dialogue natives.

```powershell
# Lister les exécutables Fiddler Classic installés et les processus actifs
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]

# Démarrer Fiddler Classic avec -noattach
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]

# Demander la fermeture normale de la fenêtre d'un processus Fiddler Classic actif
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes

# Fermer et relancer Fiddler Classic avec -noattach
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

## Capture

Activez ou désactivez la capture du proxy système Windows via Fiddler Classic sans installer ni approuver de certificats.

```powershell
# Attacher Fiddler Classic au proxy système Windows
fiddler-classic-cli capture start

# Détacher Fiddler Classic du proxy système Windows
fiddler-classic-cli capture stop
```

## Sessions

Inspectez, observez, rejouez, archivez et gérez les sessions HTTP(S) et trames WebSocket capturées. Les contenus ne sont jamais décodés ni masqués, et les chemins `.saz` doivent être absolus.

```powershell
# Lister les sessions capturées ou agréger comptes, tailles et durées (--summary)
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]

# Observer les nouvelles sessions terminées jusqu'au délai ou au nombre cible
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]

# Afficher les métadonnées et les en-têtes ordonnés sans lire les corps
fiddler-classic-cli sessions show <session-id>

# Écrire le corps brut de requête ou de réponse dans un fichier ou sur stdout (-)
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->

# Comparer métadonnées, en-têtes, durées et empreintes de corps de deux sessions
fiddler-classic-cli sessions diff <left-id> <right-id>

# Effacer toutes les sessions de Fiddler Classic
fiddler-classic-cli sessions clear --yes

# Supprimer des ID de session précis de Fiddler Classic
fiddler-classic-cli sessions remove --ids 1 2 --yes

# Enregistrer toutes les sessions ou une sélection dans une archive SAZ
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]

# Charger des sessions depuis une archive SAZ dans Fiddler Classic
fiddler-classic-cli sessions load <absolute-path.saz>

# Rejouer une session capturée via Fiddler Classic
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]

# Lister les trames WebSocket capturées pour une session tunnel
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]

# Écrire la charge utile brute d'une trame WebSocket dans un fichier ou sur stdout (-)
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

Exemples :

```powershell
# Trouver les réponses API lentes en erreur
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500

# Inspecter les métadonnées et en-têtes de la session 42
fiddler-classic-cli sessions show 42

# Enregistrer le corps brut de réponse de la session 42 sur disque
fiddler-classic-cli sessions body 42 --direction response --output response.json

# Diffuser les octets bruts de réponse de la session 42 sur stdout
fiddler-classic-cli sessions body 42 --direction response --output -

# Observer les 3 prochaines requêtes POST terminées en JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# Rejouer la session 42 sans en-têtes conditionnels et attendre la fin
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Comparer la session d'origine et la session rejouée
fiddler-classic-cli sessions diff 42 43

# Enregistrer des sessions sélectionnées dans une archive SAZ
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# Lister les 20 premières trames WebSocket de la session 50
fiddler-classic-cli sessions websocket 50 list --limit 20

# Exporter la charge utile de la trame 0 de la session 50
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

## Filtres

Options de filtrage partagées par `sessions list`, `sessions watch` et `sessions export` au format HAR :

| Option | Signification |
| --- | --- |
| `--min-id`, `--max-id` | Bornes inclusives d'ID de session (`list` et `export` HAR). |
| `--method` | Méthode HTTP exacte. |
| `--host` | Sous-chaîne d'hôte. |
| `--url` | Sous-chaîne d'URL complète. |
| `--status` | Code de statut HTTP exact. |
| `--content-type` | Sous-chaîne du `Content-Type` de réponse. |
| `--process` | Sous-chaîne du processus client. |
| `--header-name`, `--header-value` | Nom d'en-tête exact / sous-chaîne de valeur (requête ou réponse). |
| `--min-duration-ms`, `--max-duration-ms` | Plage de durée en millisecondes. |
| `--protocol` | Chaîne de protocole exacte (par exemple `HTTP/1.1`). |
| `--min-body-bytes`, `--max-body-bytes` | Plage de taille cumulée des corps de requête et de réponse en octets. |
| `--errors-only`, `--successful-only` | Sessions abandonnées ou HTTP 400+ uniquement, ou leur exclusion (mutuellement exclusifs). |
| `--body-contains` | Sous-chaîne UTF-8 exacte dans un préfixe de corps borné. |
| `--body-direction` | Côté de recherche dans le corps : `request` ou `response` (`response` par défaut). |
| `--body-search-bytes` | Octets de préfixe inspectés au maximum par session (65 536 par défaut, max 1 048 576). |

## Exports

Exportez le trafic capturé en `curl`, `raw-http` ou HAR 1.2 sans masquer les en-têtes ni les corps.

```powershell
# Exporter une session en commande cURL ou en requête HTTP brute
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]

# Exporter des sessions filtrées dans un fichier HAR 1.2
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

Exemples :

```powershell
# Afficher une commande cURL pour la session 42 sur stdout
fiddler-classic-cli sessions export 42 --format curl --output -

# Enregistrer la requête brute exacte capturée pour la session 42
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# Exporter jusqu'à 50 sessions correspondantes dans un fichier HAR 1.2
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har

# Exporter une seule session en HAR 1.2 avec des bornes d'ID inclusives
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

## Requêtes

Envoyez des requêtes `http://` ou `https://` via Fiddler Classic (`--body` et `--body-file` sont mutuellement exclusifs, max 4 Mio).

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

Exemples :

```powershell
# Envoyer une requête GET et attendre la session capturée
fiddler-classic-cli request send https://api.example.test/health --wait

# Envoyer une requête POST JSON avec un corps en ligne
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait

# Téléverser un fichier binaire avec PUT
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

## AutoResponder

Gérez les options et les règles ordonnées d'AutoResponder dans Fiddler Classic (5 000 règles max, évaluées directement par Fiddler).

```powershell
# Afficher les options AutoResponder et le nombre de règles
fiddler-classic-cli autoresponder status

# Mettre à jour les options globales d'AutoResponder
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]

# Lister les règles par ordre d'évaluation
fiddler-classic-cli autoresponder rules list

# Ajouter une règle correspondance/action
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]

# Mettre à jour des champs d'une règle existante
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]

# Déplacer une règle vers un index commençant à zéro
fiddler-classic-cli autoresponder rules move <rule-id> <index>

# Supprimer une règle
fiddler-classic-cli autoresponder rules remove <rule-id> --yes

# Effacer toutes les règles AutoResponder
fiddler-classic-cli autoresponder rules clear --yes

# Enregistrer toutes les règles dans un fichier FARX
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]

# Charger ou remplacer les règles depuis un fichier FARX
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

Exemples :

```powershell
# Ajouter une règle renvoyant un fichier local avec 150 ms de latence
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Drapeaux locaux" --latency-ms 150

# Activer AutoResponder avec transfert des non-correspondances et latence par règle
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency

# Inspecter les règles actives et leurs identifiants
fiddler-classic-cli autoresponder rules list

# Sauvegarder toutes les règles AutoResponder dans un fichier FARX
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

## Points d'arrêt

Mettez en pause, modifiez, reprenez ou abandonnez le trafic en direct dans Fiddler Classic (unique par défaut, maintien de 30 s par défaut / 300 s max, 128 armements et 128 pauses en attente max).

```powershell
# Afficher les armements actifs et les sessions actuellement en pause
fiddler-classic-cli breakpoints status

# Lister les armements de point d'arrêt actifs
fiddler-classic-cli breakpoints arms

# Armer un point d'arrêt de requête ou de réponse
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]

# Supprimer un armement actif sans reprendre les sessions déjà en pause
fiddler-classic-cli breakpoints disarm <arm-id>

# Lister les points d'arrêt actuellement en pause
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]

# Attendre un nouveau point d'arrêt en pause après un curseur de séquence
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]

# Afficher les métadonnées et les en-têtes d'un point d'arrêt en pause
fiddler-classic-cli breakpoints show <breakpoint-id>

# Modifier une requête ou une réponse en pause avant de reprendre
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]

# Reprendre une session en pause
fiddler-classic-cli breakpoints resume <breakpoint-id>

# Abandonner une session en pause
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

Exemples :

```powershell
# Armer un point d'arrêt de requête unique pour les appels POST
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Attendre jusqu'à 30 secondes qu'une requête correspondante soit mise en pause
fiddler-classic-cli breakpoints wait --timeout 30

# Inspecter la requête en pause
fiddler-classic-cli breakpoints show bp-1

# Injecter un en-tête et supprimer If-None-Match
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match

# Reprendre la requête modifiée
fiddler-classic-cli breakpoints resume bp-1

# Armer un point d'arrêt de réponse sur HTTP 500
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60

# Attendre la mise en pause de la réponse 500
fiddler-classic-cli breakpoints wait --timeout 30

# Remplacer le statut et le corps de réponse
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'

# Reprendre la réponse modifiée
fiddler-classic-cli breakpoints resume bp-2
```

## Démon

Contrôlez le démon d'arrière-plan qui relaie les requêtes et héberge le service HTTP géré (arrêt automatique sur `never` par défaut ; `idle` accepte de `1` à `10080` minutes).

```powershell
# Démarrer le démon en arrière-plan s'il ne tourne pas
fiddler-classic-cli daemon start

# Afficher l'état du processus démon, de son tube et de sa stratégie d'arrêt
fiddler-classic-cli daemon status

# Arrêter le démon en arrière-plan et son écouteur MCP HTTP
fiddler-classic-cli daemon stop

# Configurer la stratégie d'arrêt automatique après inactivité
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

## MCP

Exécutez des serveurs MCP au premier plan sur stdio ou HTTP en bouclage (les outils de corps et WebSocket renvoient 64 Kio au maximum par appel).

Serveur stdio au premier plan :

```powershell
fiddler-classic-cli mcp stdio
```

Serveur HTTP de bouclage au premier plan et gestion des jetons :

```powershell
# Démarrer le serveur MCP HTTP de bouclage au premier plan
fiddler-classic-cli mcp http [--port 8877]

# Afficher le jeton bearer HTTP par défaut
fiddler-classic-cli config token show

# Générer et enregistrer un nouveau jeton bearer HTTP par défaut
fiddler-classic-cli config token rotate
```

Groupes d'outils MCP (36 outils au total) :

- Inspection : `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Actions : `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder : `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Points d'arrêt : `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

## HTTP géré

Gérez l'écouteur MCP HTTP du démon, les clients et les connexions (désactivé et limité au bouclage par défaut, `--authentication non-loopback`, refuse toujours les en-têtes navigateur `Origin`).

```powershell
# Afficher l'état enregistré et en direct de l'écouteur HTTP géré
fiddler-classic-cli mcp service status

# Configurer mode de liaison, adresses, port, démarrage et authentification
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]

# Activer et démarrer l'écouteur HTTP géré
fiddler-classic-cli mcp service enable [--yes]

# Désactiver et arrêter l'écouteur HTTP géré
fiddler-classic-cli mcp service disable [--yes]

# Lister les clients nommés autorisés sans afficher les jetons
fiddler-classic-cli mcp clients list

# Autoriser un client nommé et afficher son jeton bearer une seule fois
fiddler-classic-cli mcp clients authorize --name "Local agent"

# Révoquer un client nommé et déconnecter ses connexions actives
fiddler-classic-cli mcp clients deauthorize <client-id> --yes

# Lister les connexions HTTP gérées actives
fiddler-classic-cli mcp connections list

# Déconnecter une connexion HTTP gérée active
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

Exemple :

```powershell
# Exiger un jeton bearer même en bouclage et démarrer automatiquement
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled

# Démarrer l'écouteur HTTP géré
fiddler-classic-cli mcp service enable

# Autoriser un client nommé pour l'automatisation
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

## Scripts PowerShell

Combinez `--json` avec les pipelines PowerShell pour automatiser l'inspection des sessions et les points d'arrêt.

Inspecter la dernière session en erreur :

```powershell
# Récupérer la session en erreur la plus récente en JSON
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    # Afficher les en-têtes et métadonnées de la session en erreur
    fiddler-classic-cli sessions show $id
    # Enregistrer son corps brut de réponse pour analyse
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

Réécrire dynamiquement une requête en pause :

```powershell
# Armer un point d'arrêt de requête unique
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null

# Attendre la prochaine requête en pause et lire son identifiant
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    # Ajouter un en-tête de trace à la requête en pause
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    # Reprendre la requête modifiée
    fiddler-classic-cli breakpoints resume $id
}
```

## Codes de sortie

Codes de sortie de processus renvoyés par toutes les commandes :

| Code | Signification |
| --- | --- |
| `0` | Succès ou affichage de l'aide. |
| `1` | Erreur interne inattendue. |
| `2` | Arguments invalides, requête invalide ou incompatibilité de protocole. |
| `3` | Fiddler Classic n'est pas installé. |
| `4` | Fiddler Classic, le pont ou le démon n'est pas disponible. |
| `5` | Opération refusée, élément introuvable, conflit ou confirmation manquante. |
| `6` | Délai d'attente dépassé. |

## Voir aussi

- [Présentation](./README.md)
- [Installation](./installation.md)
- [Types de fonctionnalités](./feature-types.md)
