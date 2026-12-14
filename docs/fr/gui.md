# Panneau Fiddler

[English](../en/gui.md) | [简体中文](../zh-Hans/gui.md) | [繁體中文](../zh-Hant/gui.md) | [日本語](../ja/gui.md) | [한국어](../ko/gui.md) | [Deutsch](../de/gui.md) | **Français** | [Español](../es/gui.md) | [Português (Brasil)](../pt-BR/gui.md) | [Русский](../ru/gui.md) | [Italiano](../it/gui.md) | [Polski](../pl/gui.md) | [Türkçe](../tr/gui.md) | [Čeština](../cs/gui.md)

Après l'installation, l'extension ajoute un onglet `Fiddler Classic CLI` dans Fiddler Classic (également accessible via `Tools -> Fiddler Classic CLI`). Il gère le démon persistant et l'écouteur MCP HTTP à travers trois sous-onglets : `MCP`, `Tubes nommés` et `Paramètres`.

## MCP

![Onglet MCP du panneau Fiddler Classic CLI](../images/gui-mcp-tab.webp)

Configurez l'écouteur MCP HTTP géré, copiez les URL de connexion et administrez les clients ainsi que les connexions actives :

- **Activer MCP HTTP** : démarre ou arrête l'écouteur MCP HTTP hébergé par le démon. L'accès distant, la désactivation de l'authentification et la déconnexion de clients actifs demandent une confirmation.
- **Liaison** : choisit les adresses locales sur lesquelles l'écouteur écoute :
  - `Bouclage` : écoute uniquement sur `127.0.0.1` (par défaut).
  - `Toutes` : écoute sur le bouclage et sur toutes les interfaces IPv4 locales actives.
  - `Sélection` : permet de cocher jusqu'à 16 cartes IPv4 locales dans la liste (les adresses enregistrées restent affichées même lorsqu'une carte est indisponible).
- **Port** : port TCP de l'écouteur (`1` à `65535`, `8877` par défaut).
- **Appliquer / Annuler / Actualiser** : enregistre les modifications en attente (redémarre l'écouteur s'il est activé), annule les modifications non enregistrées ou actualise l'état, les clients et les connexions. Les modifications en attente doivent être appliquées ou annulées avant d'activer MCP HTTP.
- **Adresses MCP** : affiche l'URL de bouclage copiable et, en cas de liaison au-delà du bouclage, les URL IPv4 LAN copiables.
- **Clients autorisés** : liste le jeton CLI par défaut et les clients nommés avec date de création, dernière vue et nombre de connexions actives.
  - `Autoriser client` : crée un client nommé (`1` à `64` caractères) et affiche son jeton bearer une seule fois.
  - `Révoquer` : révoque le client sélectionné et déconnecte ses connexions actives.
  - `Renouveler jeton` : remplace le jeton bearer CLI par défaut et déconnecte les clients qui l'utilisent.
- **Connexions actives** : liste les connexions HTTP ouvertes avec adresse distante, état d'autorisation (`autorisé`, `anonyme`, `en attente`, `refusé` ou `mixte`), noms des clients, horodatages, nombre de requêtes et l'action `Déconnecter`.

## Tubes nommés

![Onglet Tubes nommés du panneau Fiddler Classic CLI](../images/gui-named-pipes-tab.webp)

Diagnostics en lecture seule pour l'IPC local :

- **Pont** : affiche l'état de l'écouteur du pont (`En écoute`, `Démarrage`, `Nouvelle tentative`, `Arrêté` ou `Indisponible`) et le chemin copiable de son tube nommé.
- **Démon** : indique si le tube du démon CLI répond, son chemin copiable et l'identifiant de processus du démon (`PID`).
- **Protocoles** : affiche les versions de protocole des tubes nommés du pont et du démon.
- **Accès** : confirme que les tubes nommés sont restreints à l'utilisateur Windows actuel.
- **Actualiser tubes** : vérifie l'état des tubes sans démarrer le démon ni modifier les paramètres d'écoute.

## Paramètres

![Onglet Paramètres du panneau Fiddler Classic CLI](../images/gui-settings-tab.webp)

Configurez la langue, les options par défaut de démarrage et d'authentification MCP, ainsi que le cycle de vie du démon :

- **Langue** : sélectionne `Système` ou l'une des 14 langues prises en charge (`English`, `简体中文`, `繁體中文`, `日本語`, `한국어`, `Deutsch`, `Français`, `Español`, `Português (Brasil)`, `Русский`, `Italiano`, `Polski`, `Türkçe`, `Čeština`). `Valider langue` enregistre `Locale` dans `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` et met à jour le panneau immédiatement sans changer la langue de l'interface de Fiddler Classic.
- **Paramètres MCP** :
  - `Démarrage` : définit si MCP HTTP démarre en mode `Activé`, `Désactivé` ou selon son `Dernier état` au chargement de Fiddler ou au démarrage du démon.
  - `Authentification` : choisit `Hors bouclage` (par défaut : les connexions bouclage-à-bouclage ne requièrent pas de jeton bearer tandis que les autres connexions doivent s'authentifier), `Pour tous` (authentifie aussi les connexions de bouclage) ou `Aucune` (donne à tout client joignable un accès MCP complet). Désactivez MCP HTTP avant de modifier le mode d'authentification.
  - `Enregistrer` / `Annuler` : enregistre ou annule les modifications de démarrage et d'authentification.
- **Démon** :
  - Affiche l'état en direct du démon, la durée d'inactivité et le nombre d'opérations actives.
  - `Arrêt` : choisit `Jamais` (reste actif jusqu'à un arrêt manuel) ou `Inactif` (s'arrête après la durée d'inactivité configurée lorsqu'aucune tâche CLI ni requête MCP n'est active).
  - `Inactif (min)` : délai d'inactivité en minutes (`1` à `10080`, `30` par défaut) utilisé avec `Inactif`.
  - `Valider` / `Rétablir` : enregistre ou annule les modifications de la stratégie d'arrêt.
  - `Démarrer démon` / `Arrêter démon` : démarre ou reconnecte le démon, ou arrête le démon et MCP HTTP après confirmation tout en gardant Fiddler ouvert et les paramètres enregistrés intacts.
- **Versions** : affiche les versions installées de Fiddler Classic, de l'extension du pont, des protocoles de communication, de l'hôte CLI configuré et du démon actif.
- **Documentation** : ouvre le dépôt GitHub et la documentation localisée pour la langue active du panneau.
