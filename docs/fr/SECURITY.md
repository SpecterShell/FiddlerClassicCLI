# Politique de sécurité

[English](../../SECURITY.md) | [简体中文](../zh-Hans/SECURITY.md) | [繁體中文](../zh-Hant/SECURITY.md) | [日本語](../ja/SECURITY.md) | [한국어](../ko/SECURITY.md) | [Deutsch](../de/SECURITY.md) | **Français** | [Español](../es/SECURITY.md) | [Português (Brasil)](../pt-BR/SECURITY.md) | [Русский](../ru/SECURITY.md) | [Italiano](../it/SECURITY.md) | [Polski](../pl/SECURITY.md) | [Türkçe](../tr/SECURITY.md) | [Čeština](../cs/SECURITY.md)

## Signalement

Signalez les problèmes de sécurité en privé via [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new).

N'ouvrez pas d'issue publique pour une vulnérabilité présumée et ne joignez jamais de trafic capturé réel, de jetons, de cookies ou de fichiers SAZ/FARX. Fournissez une reproduction minimale utilisant des données synthétiques.

## Portée

Les correctifs de sécurité ciblent la dernière version de Fiddler Classic CLI sous Windows x64 avec Fiddler Classic 5.x et 6.x.

Fiddler Classic, son extension, la CLI et le démon d'arrière-plan s'exécutent avec les privilèges de l'utilisateur Windows actuel. Les canaux IPC locaux, la configuration enregistrée et les jetons stockés sont restreints à cet utilisateur, et les jetons clients nommés sont stockés uniquement sous forme d'empreintes SHA-256. Un autre processus exécuté sous le même utilisateur Windows peut accéder aux mêmes fichiers et points de terminaison locaux ; ce projet n'isole pas les logiciels malveillants du même utilisateur.

## Données capturées

Les sessions Fiddler contiennent souvent des mots de passe, cookies, clés API et données personnelles. Fiddler Classic CLI renvoie les en-têtes, corps et trames WebSocket capturés tels quels sans les masquer ni les modifier.

- Traitez la sortie terminal, les journaux MCP, les exports (`curl`, `raw-http`, `har`) et les fichiers SAZ/FARX comme des données sensibles.
- `sessions list --summary` omet les en-têtes et les corps, mais inclut toujours les noms d'hôtes et les compteurs.
- `doctor --output` écrit un rapport contenant uniquement des métadonnées (versions, capacités, état de l'écouteur et messages d'erreur fixes) sans trafic, jetons, noms de clients, IP LAN ni chemins locaux. Vérifiez-le avant de le partager.

## MCP HTTP

Deux écouteurs HTTP existent :

- `mcp http` (premier plan) : toujours limité au bouclage et requiert toujours un jeton bearer.
- `mcp service` (géré par le démon) : désactivé et limité au bouclage par défaut, avec `--authentication non-loopback`.

Modes d'authentification pour `mcp service` :

| Mode | Comportement |
| --- | --- |
| `required` | Chaque requête doit inclure un jeton bearer valide. |
| `non-loopback` | Par défaut. Ignore le contrôle bearer uniquement lorsque les IP locale et distante du socket sont toutes deux en bouclage. |
| `none` | Ignore le contrôle bearer pour tous les clients joignables. Nécessite une confirmation. |

Règles clés :

- Les en-têtes `Host`, `Forwarded` et `X-Forwarded-For` n'accordent jamais l'exemption `non-loopback` ; les requêtes vers une IP LAN exigent un jeton même depuis la même machine.
- Avec `non-loopback` ou `none`, d'autres comptes Windows sur la même machine et des proxys inverses locaux se connectant en bouclage peuvent atteindre l'écouteur avec un accès MCP complet. Utilisez `required` sur les machines partagées ou derrière des relais locaux.
- Les liaisons distantes (`all` ou adresses `selected` hors bouclage) utilisent HTTP en clair et exigent une confirmation explicite. Toute personne sur le trajet réseau peut lire le trafic et réutiliser les jetons bearer.
- Les deux écouteurs HTTP refusent toute requête contenant un en-tête navigateur `Origin` (HTTP 403), même avec des identifiants valides. Les requêtes anonymes exigent aussi un en-tête `Host` correspondant à l'adresse et au port du socket récepteur (ou `localhost` en bouclage) pour bloquer le DNS rebinding.
- Arrêtez `mcp service` avant de modifier son mode de liaison, son port ou son mode d'authentification. La révocation d'un jeton client rejette immédiatement les nouvelles requêtes et déconnecte les connexions HTTP gérées actives de ce client.
- Les métadonnées client (`clientInfo` et capacités) ne sont pas fiables et n'accordent jamais d'autorisation.

## Accès local

- `capture start` et `capture stop` ne font qu'attacher ou détacher Fiddler Classic du proxy système Windows. Arrêter la capture ne bloque pas les clients acheminés directement vers le port proxy de Fiddler.
- Ce projet ne génère, n'installe et n'approuve jamais de certificats TLS, et ne modifie jamais les règles du pare-feu Windows ni les routes réseau. Le déchiffrement HTTPS se configure uniquement dans Fiddler Classic.
- `scripts/install.ps1` vérifie l'empreinte SHA-256 GitHub avant d'exécuter `fiddler-classic-cli.exe` (et requiert une entrée `SHA256SUMS` correspondante pour les installations ZIP locales). Sans `-SkipSkills`, il lance le premier outil disponible parmi `pnpx`, `pnpm`, `npx` ou `corepack` dans `PATH` pour installer la compétence d'agent. N'exécutez que des versions et scripts provenant de sources de confiance.

## Modifications du trafic

- Les règles AutoResponder sont transmises directement à Fiddler Classic. Les actions natives peuvent rediriger, retarder, rejeter, synthétiser des réponses ou lire des fichiers accessibles à l'utilisateur Windows actuel. Vérifiez les règles proposées par un agent avant de les activer.
- Les points d'arrêt mettent en pause et modifient les requêtes ou réponses en direct avant leur transfert. Les armements gérés sont uniques par défaut et libèrent le trafic après un délai de maintien borné ; les pauses manuelles définies dans Fiddler n'ont pas de délai côté pont.
- Les opérations destructives (`app close|restart`, effacement des sessions ou règles, suppression de règles, écrasement de SAZ/FARX/exports, abandon de points d'arrêt, révocation de jetons, déconnexion de clients et activation de HTTP distant ou non authentifié) exigent une confirmation explicite (`--yes` en CLI ou l'argument de confirmation en MCP).
- `app close` et `app restart` vérifient que le processus appartient à l'utilisateur actuel, demandent une fermeture normale de la fenêtre et ne forcent jamais l'arrêt de Fiddler ni la fermeture des boîtes de dialogue natives.
- `daemon stop` et l'arrêt automatique après inactivité ne révoquent pas les jetons et ne désactivent pas les stratégies de démarrage HTTP enregistrées ; désactivez le service géré ou révoquez les identifiants pour mettre fin à l'accès.
