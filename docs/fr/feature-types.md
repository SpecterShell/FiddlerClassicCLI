# Types de fonctionnalités

[English](../en/feature-types.md) | [简体中文](../zh-Hans/feature-types.md) | [繁體中文](../zh-Hant/feature-types.md) | [日本語](../ja/feature-types.md) | [한국어](../ko/feature-types.md) | [Deutsch](../de/feature-types.md) | **Français** | [Español](../es/feature-types.md) | [Português (Brasil)](../pt-BR/feature-types.md) | [Русский](../ru/feature-types.md) | [Italiano](../it/feature-types.md) | [Polski](../pl/feature-types.md) | [Türkçe](../tr/feature-types.md) | [Čeština](../cs/feature-types.md)

Chaque fonctionnalité publique de Fiddler Classic CLI est classée selon la part de son comportement assurée par Fiddler Classic lui-même par rapport au code côté hôte.

## Types

| Type | Signification |
| --- | --- |
| `Native` | Appelle directement Fiddler Classic et lui laisse la correspondance, les règles, la relecture, l'archivage ou le comportement proxy. |
| `Native adapter` | Encapsule une fonction de Fiddler Classic avec des ID stables, des lectures par blocs, des délais ou une sortie structurée sans remplacer le moteur sous-jacent. |
| `Custom` | Fournit une analyse en lecture seule ou un formatage d'exportation sur les données brutes capturées par Fiddler Classic. |
| `Hybrid` | Associe un hook ou une action native de Fiddler à une orchestration, un filtrage ou une attente bornée côté hôte. |
| `Host` | S'exécute hors de Fiddler Classic (CLI, démon, serveurs MCP, installeur, configuration ou gestion de processus). |

## Matrice

| Domaine | Type | Notes |
| --- | --- | --- |
| Capture proxy (`capture start`, `capture stop`) | `Native` | Bascule directement l'attachement au proxy système de Fiddler Classic. |
| Archives SAZ (`sessions save`, `sessions load`) | `Native` | Utilise la lecture et l'écriture SAZ natives de Fiddler Classic. |
| Relecture et envoi (`sessions replay`, `request send`) | `Native` | Met les requêtes en file d'attente via Fiddler Classic ; `--wait` ajoute une attente bornée (`Hybrid`). |
| Règles AutoResponder et fichiers `.farx` | `Native adapter` | Délègue l'évaluation des règles et les E/S `.farx` à Fiddler Classic tout en exposant des ID de règle stables. |
| Points d'arrêt (`breakpoints *`) | `Hybrid` | Utilise les hooks requête/réponse de Fiddler Classic avec délais de maintien bornés, filtres d'armement et modification à distance. |
| Liste de sessions, détails, corps bruts, WebSockets | `Native adapter` | Capture un instantané de l'état des sessions Fiddler avec pages bornées et lectures par blocs d'octets bruts. |
| Surveillance (`sessions watch`, `wait_for_network_request`) | `Hybrid` | Attend les événements de fin de session Fiddler avec filtrage et délais. |
| Résumé, comparaison et exports (`curl`, `raw-http`, `har`) | `Custom` | Calcule les agrégats, différences et fichiers d'exportation depuis les données capturées sans modification. |
| Contrôle d'application (`app detect`, `open`, `close`, `restart`) | `Host` | Inspecte, lance (`-noattach`) et ferme normalement les processus Fiddler de l'utilisateur actuel. |
| Pont, démon, MCP stdio/HTTP, config, `doctor` | `Host` | Gère les fichiers d'extension locaux, le cycle de vie du démon, les transports MCP, les jetons, la langue et les diagnostics. |
| Panneau Fiddler (`MCP`, `Tubes nommés`, `Paramètres`) | `Hybrid` | Hébergé dans Fiddler Classic et relié au démon local pour l'état et la configuration. |

## Tests en direct

Par défaut, `dotnet test` s'exécute sans lancer ni modifier Fiddler Classic. Les tests d'intégration en direct sur Fiddler sont activés explicitement via des variables d'environnement et restaurent l'état initial à la fin :

| Variable d'environnement | Portée |
| --- | --- |
| `FIDDLER_CLASSIC_INTEGRATION=1` | Vérifications en lecture seule sur une instance Fiddler Classic active. |
| `FIDDLER_CLASSIC_AUTOMATION_INTEGRATION=1` | Tests en direct de relecture, d'envoi, d'AutoResponder et de points d'arrêt. |
| `FIDDLER_CLASSIC_DESTRUCTIVE_INTEGRATION=1` | Tests en direct d'effacement et de suppression de sessions. |
| `FIDDLER_CLASSIC_PROXY_INTEGRATION=1` | Tests en direct de bascule du proxy système. |
| `FIDDLER_CLASSIC_PIPE_NAME` | Nom de tube facultatif pour isoler les tests. |

## Voir aussi

- [Présentation](./README.md)
- [Installation](./installation.md)
- [Référence CLI](./cli.md)
