# Plan du jalon M1 : prototype solo

Rappel du GDD (section 13) : arène grise, contrôleur première personne, barre d'inventaire, caisse et planche,
coup à main nue avec ragdoll sur un mannequin, buste avec inclinaison, jauge et chute. Sans réseau, sans graphismes.

**Critères d'acceptation** (validés par un humain, manette en main) :
1. Lancer une caisse est satisfaisant.
2. Faire tomber le buste seul prend 1 à 2 minutes.
3. 60 images/s avec 50 caisses.

## Architecture

Deux couches, pour préparer le multijoueur (règle de la section 0 : toute la logique doit pouvoir tourner chez l'hôte) :

- **Logique pure** (`Scripts/Core/`, assembly `BustWars.Core`, sans référence à UnityEngine) : règles du buste,
  inventaire, phases de partie, générateurs, configuration. Elle ne connaît ni les GameObjects ni la physique.
  Elle est déjà écrite et testée hors Unity (voir `tests/`).
- **Couche Unity** (`Scripts/Player`, `Scripts/Bust`…) : MonoBehaviours qui lisent les entrées, gèrent la physique
  et l'affichage, et appellent la logique pure. Au jalon M2, seule cette couche apprendra le réseau : l'hôte
  exécute la logique pure, les clients affichent l'état reçu.

Configuration : `Config/balance.json` (dans `unity/Assets/_Project/`), seul fichier d'équilibrage.
Unity le lit au démarrage avec `JsonUtility` ; la logique pure ne reçoit que l'objet `BalanceConfig` déjà rempli.

## Préparation (une fois, sur ton PC)

Guide détaillé, pas à pas : `docs/INSTALL_UNITY.md`.

1. Installer Unity Hub, puis **Unity 6** (dernière version LTS), avec le module Windows Build Support.
2. Créer le projet dans `unity/` avec le modèle **Universal 3D** (URP).
3. Activer le **nouveau système d'entrées** (Input System) quand Unity le propose.
4. Vérifier que Unity a bien repris les scripts déjà présents dans `unity/Assets/_Project/` et qu'il n'y a
   aucune erreur dans la console.
5. Si disponibles : installer le plugin Unity pour Claude Code et le MCP Unity (GDD section 12).
6. Committer les fichiers générés (`Assets/`, `Packages/`, `ProjectSettings/`, et tous les `.meta`).

## Étapes

Chaque étape se termine par un test en jeu et un commit. Les paramètres de sensation sont exposés dans l'inspecteur.
Chaque étape respecte la définition de « terminé » de `docs/QUALITY.md` : notamment un son provisoire et un effet
simple pour chaque action, et aucune erreur dans la console.

| # | Étape | Scripts Unity | Test en jeu |
| --- | --- | --- | --- |
| 1 | Chargement de la config | `Config/BalanceLoader` | La console affiche « Balance loaded », une valeur modifiée dans le JSON est prise en compte au lancement |
| 2 | Arène grise | (scène `Arena_Greybox`) | Les îles, ponts et tremplins de `docs/MAP.md` en cubes gris, tomber sous la carte remet le joueur au départ |
| 3 | Contrôleur première personne | `Player/PlayerMotor`, `Player/PlayerLook`, `Player/PlayerInputReader` | Marcher (ZQSD), sprinter, sauter 1,2 m, monter une marche de 0,5 m, ne pas franchir 2,5 m. **Fluidité** (GDD section 4) : départ et arrêt quasi immédiats, contrôle en l'air, saut tolérant au bord et à l'atterrissage, aucun effet lourd. C'est l'étape la plus importante à régler à la main. **Déjà écrit** : règles dans `Core/Player/MovementModel` (testées), scripts Unity + `Player/CameraFeel`, scène générée par le menu **Bust Wars > Create Movement Test Scene**. Réglages de départ issus de `tools/movement_lab/` |
| 3b | Tremplins | `Player/LaunchPad` | Le tremplin envoie au centre en environ 2 s, l'arrivée est lisible |
| 4 | Objets physiques | `Inventory/WorldItem` (caisse, planche) | 50 caisses posées : 60 images/s, les caisses immobiles se mettent en veille |
| 5 | Inventaire | `Inventory/PlayerInventory` (appelle `Core.Inventory`), `UI/HotbarView` | Ramasser (E), changer d'emplacement (1-5, molette), empiler, lâcher (G) un exemplaire |
| 6 | Lancer | `Inventory/ItemThrower` | Clic gauche : lancer ; clic droit maintenu : lancer chargé. Trajectoire courbe, pas d'aide à la visée. **Critère 1** |
| 7 | Main nue et mannequin | `Combat/HandAttack`, `Combat/Ragdoll`, `Combat/TrainingDummy` | Le coup pousse le mannequin de 2 m ; un objet lancé fort le met en ragdoll 1,5 s |
| 8 | Buste | `Bust/BustController` (appelle `Core.BustTilt`), `Bust/BustHitZone` | Les caisses font pencher le buste de 2° dans la direction du choc ; pousser le redresse ; redressement seul après 20 s |
| 9 | Jauge et chute | `UI/TiltGaugeView`, `Bust/BustFall` | La jauge suit l'angle ; à 35°, le buste devient un rigidbody et tombe ; message « Victoire » |
| 9b | Sensations | `Feel/HitStop`, `Feel/CameraShake`, `Audio/SfxPlayer` | Micro-arrêt sur les impacts forts, tremblement réglable et désactivable, sons avec variation de hauteur (valeurs `feel` de `balance.json`) |
| 10 | Réglages et mesure | `Debug/DebugOverlay` | Images/s, angle du buste, chrono. **Critères 2 et 3** chronométrés |

Notes :
- Étape 8 : le maillet n'existe pas encore au M1. Les zones « haut » et « base » sont déjà posées sur le buste
  (tête et épaules de Bustus), pour être prêtes au M3.
- Critère 2 : avec des caisses (+2°), il faut 18 lancers réussis. Si c'est trop rapide ou trop lent, on règle
  `lightHitDeg` dans `balance.json`, pas dans le code.
- Le buste du M1 est une forme grise simple (une boîte pour les épaules, une sphère pour la tête).

## Fin du M1

1. Passe au profileur sur la scène avec 50 caisses : 60 images/s, aucune allocation par image dans les scripts.
2. Revue de code (`/code-review`) et corrections.
3. Session de test notée dans `docs/PLAYTESTS.md`.
4. Validation humaine des 3 critères d'acceptation et des critères de qualité (GDD section 13).

## Ce qui n'est pas dans M1

Réseau, PV et mort, armes autres que la main, or et boutique, construction, phases de partie, Bustus final.
La logique pure de certains de ces sujets existe déjà (phases, générateurs) : elle attendra son jalon.
