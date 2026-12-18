# Choix techniques : recherches préparatoires

Recherches du 14/12/2026, faites avant le jalon M1. Les choix définitifs du réseau se font au jalon M2,
après un court essai (GDD section 12). Ce document prépare cet essai.

## Moteur et paquets Unity

| Sujet | Choix proposé | Raison |
| --- | --- | --- |
| Version | Unity 6, dernière LTS | GDD section 12 ; Netcode for GameObjects 2.x et FishNet 4.x la prennent en charge |
| Rendu | URP (modèle « Universal 3D ») | Léger, adapté au low poly et au futur cel-shading |
| Entrées | Input System (nouveau) | Remappage des touches prévu par le GDD (AZERTY par défaut) |
| Arène grise | ProBuilder | Monter `docs/MAP.md` en blocs sans quitter Unity |

## Réseau : FishNet ou Netcode for GameObjects

| Critère | FishNet + FishySteamworks | Netcode for GameObjects + transport Facepunch |
| --- | --- | --- |
| Prix | Gratuit (une version Pro payante existe) | Gratuit |
| Unity 6 | Pris en charge (version 4.7.3R, septembre 2026) | Pris en charge (NGO 2.x, paquet officiel) |
| Transport Steam | FishySteamworks, maintenu par l'auteur de FishNet, mode pair-à-pair par le relais Steam | Transport Facepunch, contribution de la communauté, prise en charge de Unity 6 non confirmée |
| Prédiction côté client | Intégrée | À construire soi-même ou presque |
| Documentation | Bonne, communauté active | Officielle Unity, mais le transport Steam est à part |

**Recommandation : FishNet avec FishySteamworks**, à confirmer par l'essai du M2.
La raison principale est la **prédiction côté client**. L'hôte fait autorité sur tout (GDD section 12) ;
sans prédiction, un client sentirait un retard entre sa touche et son mouvement, à chaque milliseconde de
latence. Ce serait exactement l'effet « lourd » à éviter (GDD section 4). Avec la prédiction, le client
bouge tout de suite et l'hôte corrige si besoin.

**Compensation de latence** (GDD section 4, « ce qu'on voit est ce qu'on touche ») : quand un client frappe
ou tire, l'hôte replace les zones de touche des autres joueurs là où le client les voyait au moment du
clic, vérifie le coup, puis les remet en place. FishNet propose ce mécanisme (retour en arrière des
collisions) : vérifier au M2 qu'il est disponible dans la version gratuite et qu'il couvre les coups au
corps à corps comme les flèches. Limiter le retour en arrière (par exemple 200 ms) pour qu'un joueur très
lagué ne touche pas quelqu'un déjà à l'abri depuis longtemps.

Ce qui est fait (sans le module payant de FishNet) : l'hôte garde 64 pas de position de chaque joueur
(`PredictedMotor.TryPast`). Corps à corps : le client dit ce qu'il a touché, l'hôte vérifie que le corps y était
dans les `network.rewindSec` (0,6 s). Flèches, briques, caisses et balle d'échange lancées par un client : l'hôte
compare chaque pas du projectile avec les corps tels que ce client les voyait (`Combat/SeenFlight`, retard annoncé
par le client et borné par `network.projectileRewindSec`, 0,4 s) ; le client voit son projectile partir tout de suite
(`Combat/FlightGhost`), le vrai prend le relais. Non compensés : boule de bowling (elle roule) et bombe (zone d'effet).

**Contacts entre joueurs** : deux joueurs ne se bloquent pas, et l'or et les armes au sol ne bloquent pas les joueurs (`Player/PhysicsLayers`,
calques `Player` et `LooseItem`). Un client voit les autres un peu en retard : un corps solide l'arrêtait ailleurs que chez l'hôte, d'où
des recalages à chaque pas. Ne pas rendre solide pour un joueur un objet qui bouge sans raison de jeu forte.

Points d'attention relevés dans la documentation :
- Steam refuse qu'une même machine se connecte à elle-même entre deux builds : pour tester à deux, il faut
  deux PC et deux comptes Steam. Un seul exécutable peut en revanche être hôte et client à la fois.
- Pendant le développement, on peut utiliser le transport réseau local de FishNet (Tugboat) pour tester
  sans Steam, puis passer à FishySteamworks.
- App ID de test : 480 (valeur par défaut de FishySteamworks, comme prévu par le GDD).

## Bibliothèque Steam

**Steamworks.NET** : c'est celle qu'utilise FishySteamworks. Sa version actuelle est construite sur le
SDK Steamworks 1.65, qui contient l'API Timeline (les marqueurs de l'enregistrement de jeu, GDD section 11.2).
Je n'ai pas trouvé de note de version qui confirme noir sur blanc que Steamworks.NET expose déjà cette API :
à vérifier dans le paquet au moment de l'installer (chercher `SteamTimeline`).
**Vérifié au M6** : la version installée (2025.165.0) expose bien `SteamTimeline` (marqueurs, mode de jeu, phases).

## Assets gratuits

| Source | Licence | À vérifier |
| --- | --- | --- |
| Kenney | CC0 (domaine public), usage commercial libre, crédit non obligatoire | Le logo et la marque Kenney ne sont pas couverts |
| Quaternius | CC0, usage commercial libre, crédit non obligatoire | Interdit de revendre les modèles bruts |
| KayKit | Indiqué CC0 sur les pages itch.io, mais pas de déclaration officielle trouvée | Lire le fichier de licence fourni avec chaque pack avant de l'utiliser |

Règle : garder le fichier de licence de chaque pack à côté des assets, dans `unity/Assets/ThirdParty/<pack>/`.
Pas d'assets générés par IA (GDD section 11).

## Sources

- [Documentation FishySteamworks](https://fish-networking.gitbook.io/docs/fishnet-building-blocks/transports/fishysteamworks)
  et [dépôt GitHub](https://www.github.com/FirstGearGames/FishySteamworks)
- [FishNet sur l'Asset Store](https://marketplace.unity.com/packages/tools/network/fishnet-networking-evolved-207815)
- [Netcode for GameObjects 2.8, documentation Unity](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.8/manual/index.html)
  et [transports](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.8/manual/advanced-topics/transports.html)
- [Guide NGO + Steam (Facepunch)](https://www.github.com/MrRobinOfficial/Guide-UnitySteamNetcodeGameObjects)
- [Steamworks.NET](https://github.com/rlabrecque/Steamworks.NET/blob/master/com.rlabrecque.steamworks.net/README.md)
  et [API ISteamTimeline](https://partner.steamgames.com/doc/api/ISteamTimeline)
- [Licence Kenney](https://kenney.nl/support), [guide des licences d'assets](https://app.cinevva.com/guides/game-asset-licenses)
