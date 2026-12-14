# Suivi du projet Bust Wars

## État actuel

- Base du projet posée : dépôt Git, `.gitignore` (Unity et fichiers système), `CLAUDE.md`,
  `docs/GDD.md` (v1.19), `docs/PROGRESS.md`, `docs/BRAINSTORM.md`.
- Documents de préparation : `docs/M1_PLAN.md` (plan du M1), `docs/MAP.md` + `docs/map_topdown.svg` (carte),
  `docs/TECH.md` (réseau, Steam, assets), `docs/QUALITY.md` (charte qualité), `docs/AUDIO_VFX.md` (sons et effets
  de chaque action), `docs/UI.md` + `docs/hud_mockup.svg` (interface).
- Règles du jeu écrites en C# sans Unity dans `unity/Assets/_Project/Scripts/Core/` : inclinaison du buste,
  inventaire, boutique, phases de partie, générateurs d'or, configuration (M1), et en avance sur M3 à M5 :
  PV, régénération, mort, réapparition, invulnérabilité, résistance des constructions, règles de pose,
  objets rares, titres de fin de partie, traduction, résolution des coups (tête, élan) et modèle de déplacement
  (`Core/Player/MovementModel`). 93 tests passent (`tests/`).
- Scripts Unity du M1 écrits (assembly `BustWars.Game`) : `Config/BalanceLoader`, `Player/PlayerInputReader`,
  `PlayerLook`, `PlayerMotor`, `CameraFeel`, et l'outil d'éditeur **Bust Wars > Create Movement Test Scene**.
  Compilation vérifiée hors Unity (assemblies de référence Unity) ; **pas encore lancés dans Unity**.
- Terrain d'essai des déplacements dans le navigateur : `tools/movement_lab/`.
- Maquettes de la direction artistique : `tools/style_preview/`, images dans `docs/art/`.
- `unity/Assets/_Project/Config/balance.json` : fichier d'équilibrage unique.
- `unity/Assets/_Project/Localization/` : textes du jeu en français et en anglais (111 clés).
- Outils : `tools/balance_check.py` (calculs d'équilibrage), `tools/map_svg.py` (schéma de la carte),
  `tools/hud_svg.py` (maquette de l'écran de jeu).
- Unity pas encore installé : le projet Unity lui-même (scènes, paramètres) n'existe pas encore.

## Jalon en cours

**Pré-production** : brainstorming et clarification du GDD avant le jalon M1 (prototype solo).
M1 démarrera une fois Unity 6 installé et les points flous du GDD tranchés.

## Prochaine tâche

Sur ton PC : suivre `docs/INSTALL_UNITY.md` (installer Unity 6, créer le projet dans `unity/`, générer la scène de
test, jouer). Puis régler les déplacements à la main dans Unity (étape 3 du M1) et dérouler les autres étapes.
À confirmer en test : les 3 corrections d'équilibrage de la v1.6 (section 17 du GDD).
En attente d'avis : glissade, sprint automatique, pose en ligne (`docs/BRAINSTORM.md`).

## Décisions récentes

- 14/12/2026 : M1 lancé côté code : modèle de déplacement en C# pur (93 tests), scripts Unity du joueur et scène de test générée automatiquement ; guide `docs/INSTALL_UNITY.md`.
- 14/12/2026 : GDD v1.19. Déplacements « Vivant » (souples, légère inertie, caméra et arme vivantes, sons) repris dans `balance.json` ; la glissade reste à valider.
- 14/12/2026 : terrain d'essai des déplacements jouable dans le navigateur (`tools/movement_lab/`), pour régler la fluidité avant Unity ; gravité 22 m/s² et chute ×1,2 ajoutées à `balance.json`.
- 14/12/2026 : GDD v1.18. S'accroupir, coup à la tête, élan, pas d'avantage en sautant ; règles codées dans `Core/Combat/HitResolver.cs` (79 tests au vert).
- 14/12/2026 : GDD v1.17. Jeu de skill : aucun hasard dans le combat, zone de touche = silhouette, coups lisibles, compensation de latence ; personnages en petits légionnaires.
- 14/12/2026 : GDD v1.16. Construction sans friction : orientation automatique, accroche intelligente, aperçu vert ou rouge ; pas d'annulation de pose.
- 14/12/2026 : GDD v1.15. Bustus jumeaux, statue du père au centre ; ciel qui suit les phases.
- 14/12/2026 : GDD v1.14. Direction artistique : « le petit empire de Bustus », cel-shading avec contours (maquettes dans `docs/art/`).
- 14/12/2026 : GDD v1.13. Français et anglais au lancement ; textes dans des tables de traduction testées.
- 14/12/2026 : GDD v1.11. Exigence de qualité : définition de « terminé », budgets de performance, sensations
  de jeu, sessions de test (`docs/QUALITY.md`) ; tests lancés automatiquement sur GitHub.
- 14/12/2026 : GDD v1.10. Objets rares non cumulables sur le piédestal ; on peut casser ses propres pièces.
- 14/12/2026 : GDD v1.9. Une seule route fixe passant par le centre, les contournements se construisent ; tremplins gardés.
- 14/12/2026 : GDD v1.8. Prédiction côté client des déplacements ; FishNet + FishySteamworks recommandés (à confirmer au M2).
- 14/12/2026 : GDD v1.7. Déplacements très fluides (marche 6 m/s, sprint 9 m/s, contrôle en l'air) ; chemins reliés et tremplins.
- 14/12/2026 : `balance.json` devient le fichier de référence des valeurs ; le GDD garde les valeurs de départ.
- 14/12/2026 : GDD v1.6. Socle renforcé 20 or, générateur central ×1,5, objets rares toutes les 90 s (60 s en tension).
- 14/12/2026 : GDD v1.5. Bouton Revanche ; Entraînement libre au lieu d'un tutoriel ; astuces de chargement.
- 14/12/2026 : GDD v1.4. Clips via les marqueurs Steam et les titres de fin de partie ; titre « Bust Wars » gardé.
- 14/12/2026 : GDD v1.3. Objets rares : bombe, boule de bowling, aimant, boule d'échange.
  Le buste devient Bustus, mascotte expressive (section 11.1 du GDD).
- 14/12/2026 : GDD v1.2. Tout se détruit et tout se contourne ; nouvelle arme : la pioche ; tir allié sans
  dégâts ; invulnérabilité de 2 s à la réapparition ; générateur proportionnel à la taille de l'équipe.
- 14/12/2026 : GDD v1.1. Tout s'empile sauf les armes ; construction autour du buste adverse autorisée.
- 14/12/2026 : recommandations de Claude acceptées en bloc (détail dans `docs/BRAINSTORM.md`,
  « Idées validées ») : buste en vecteur, cales, filet, phases à 15 et 25 min, bélier et skins reportés.
- 14/12/2026 : le GDD v1.0 est la source de vérité. Projet Unity prévu dans `unity/`.
- 14/12/2026 : code et commentaires en anglais, documentation en français.

## Bugs connus

Aucun (pas encore de code).

## Journal des sessions

### 14/12/2026 : base du projet
- Ajout du GDD v1.0 dans `docs/`, création de `CLAUDE.md`, `PROGRESS.md`, `BRAINSTORM.md` et `.gitignore`.
- Création de l'arborescence `docs/`, `unity/`, `tools/` ; premier commit poussé sur GitHub.
- Relecture critique du GDD : 5 questions, tranchées dans la foulée (GDD v1.1).
- Deuxième série : destruction et contournement des défenses (GDD v1.2), 7 objets rares proposés.
- Troisième série : 4 objets rares retenus, identité du buste (Bustus) créée (GDD v1.3).
- Clips et titre du jeu tranchés (GDD v1.4). Le GDD est prêt pour lancer le jalon M1.
- Revanche et Entraînement tranchés (GDD v1.5) ; ajout de `tools/balance_check.py`, qui relève 3 points à surveiller.
- Ces 3 points corrigés dans les valeurs de départ (GDD v1.6).

### 14/12/2026 (suite) : préparation du M1 sans Unity
- Plan du M1, plan de la carte avec schéma, recherches techniques (FishNet recommandé, licences des assets).
- Règles du jeu en C# pur dans le projet Unity, compilées avec les limites de Unity, 42 tests qui passent.
- Retours de l'utilisateur intégrés : déplacements fluides (GDD v1.7), puis une seule route fixe (GDD v1.9).
- Règles des jalons M3 à M5 écrites en avance dans `Core` (combat, constructions, objets rares, titres), 66 tests.
- Charte qualité (`docs/QUALITY.md`), critères de qualité par jalon, journal des tests (`docs/PLAYTESTS.md`), tests automatiques sur GitHub.
- Liste des sons et effets de chaque action, spécification de l'interface et maquette de l'écran de jeu.
- Traduction français / anglais : tables de textes, système de traduction et tests (73 tests au total).

### 14/12/2026 (suite) : direction artistique, sensations et début du M1
- Maquettes 3D du style « petit empire de Bustus » (cel-shading), du ciel par phase et des personnages légionnaires (`docs/art/`).
- Construction sans friction, jeu de skill (accroupi, tête ×1,5, élan) : GDD v1.14 à v1.18.
- Terrain d'essai des déplacements dans le navigateur, réglé avec l'utilisateur jusqu'au préréglage « Vivant » (GDD v1.19).
- Modèle de déplacement en C# pur (`Core/Player/MovementModel`), 93 tests.
- Scripts Unity du joueur, outil qui génère la scène de test, guide `docs/INSTALL_UNITY.md`. Compilation vérifiée
  hors Unity ; reste à les lancer dans Unity.
