# Suivi du projet Bust Wars

## État actuel

- Base du projet posée : dépôt Git, `.gitignore` (Unity et fichiers système), `CLAUDE.md`,
  `docs/GDD.md` (v1.29), `docs/PROGRESS.md`, `docs/BRAINSTORM.md`.
- Documents de préparation : `docs/M1_PLAN.md` (plan du M1), `docs/MAP.md` + `docs/map_topdown.svg` (carte),
  `docs/TECH.md` (réseau, Steam, assets), `docs/QUALITY.md` (charte qualité), `docs/AUDIO_VFX.md` (sons et effets
  de chaque action), `docs/UI.md` + `docs/hud_mockup.svg` (interface).
- Règles du jeu écrites en C# sans Unity dans `unity/Assets/_Project/Scripts/Core/` : inclinaison du buste,
  inventaire, boutique, phases de partie, générateurs d'or, configuration (M1), et en avance sur M3 à M5 :
  PV, régénération, mort, réapparition, invulnérabilité, résistance des constructions, règles de pose,
  objets rares, titres de fin de partie, traduction, résolution des coups (tête, élan) et modèle de déplacement
  (`Core/Player/MovementModel`), tremplins (`LaunchArc`) et lancer (`ThrowRules`). 110 tests passent (`tests/`, sur GitHub).
- Scripts Unity du M1 écrits (assembly `BustWars.Game`) : `Config/BalanceLoader`, `Player/PlayerInputReader`,
  `PlayerLook`, `PlayerMotor`, `CameraFeel`, et l'outil d'éditeur **Bust Wars > Create Movement Test Scene**.
- **Projet Unity créé** dans `unity/` : Unity **6000.7.0f1 LTS**, URP (modèle Universal 3D), projet local sans
  Unity Cloud, Input System 6.7.0, package `com.unity.pipeline` (pilotage de l'éditeur par le CLI Unity).
  Scène `Assets/_Project/Scenes/Movement_Test.unity` générée ; console à 0 erreur et 0 avertissement ; en Play,
  `balance.json` se charge et le joueur est posé au sol. **Sensations pas encore testées à la main.**
- **M1 étape 1** (chargement de la config) : vérifiée, une valeur modifiée dans `balance.json` est lue au lancement.
- **M1 étape 2** (arène grise) : **Bust Wars > Create Arena Greybox** construit `Arena_Greybox.unity` d'après
  `docs/MAP.md` (bases bleue et orange, ponts avec rampe, île centrale, repères : socle, réapparition, boutique,
  générateurs, tremplins). `Player/FallRespawn` : sous `arena.deathHeightY` (−30), sifflement et fondu au noir,
  retour au départ, « pop » et nuage (sons provisoires générés par `Audio/ProceduralSfx`). Vérifié par le CLI
  (sol continu sur toute la route, retour au départ dans les deux scènes, 0 erreur / 0 avertissement).
  **Reste à tester à la main** : sensation du fondu et des sons, temps de course réels (MAP.md).
- **M1 étape 3b** (tremplins) : `Player/LaunchPad` + `Core/Player/LaunchArc` ; vol en cloche de 2 s sans contrôle
  (`arena.launchFlightSec`), « boing », vent, traînée, champ de vision élargi. Vérifié : atterrissage à 0,4 m du disque vert.
- **M1 étapes 4 à 10** écrites et vérifiées par le CLI dans `Arena_Greybox` :
  caisses, planches, briques physiques (`Inventory/WorldItem`, mise en veille) ; inventaire (E ramasser, 1-5 et
  molette, G lâcher) et barre d'objets ; lancer (clic gauche rapide, clic droit chargé, anneau de charge) ;
  main nue (pousse le mannequin de 2,15 m), mannequin en ragdoll 1,5 s sur un lancer chargé ; buste orange
  (+2° par caisse, poussée qui le redresse, chute à 35° après 19 caisses, « Victoire ! ») ; jauge ; micro-arrêt
  et tremblement ; sons et effets provisoires générés par le code ; interface de mesure (F1, F5 : 50 caisses,
  F6 : buste remis debout). Mesure : 111 objets physiques, 480 à 540 images/s dans l'éditeur, 110 en veille.
  **Rien n'a encore été testé à la main** (critères 1 et 2 : sensation du lancer, temps réel pour faire tomber le buste).
- Terrain d'essai des déplacements dans le navigateur : `tools/movement_lab/`.
- Maquettes de la direction artistique : `tools/style_preview/`, images dans `docs/art/`.
- `unity/Assets/_Project/Config/balance.json` : fichier d'équilibrage unique.
- `unity/Assets/_Project/Localization/` : textes du jeu en français et en anglais (251 clés).
- Outils : `tools/balance_check.py` (calculs d'équilibrage), `tools/map_svg.py` (schéma de la carte),
  `tools/hud_svg.py` (maquette de l'écran de jeu).
- Outils installés sur le PC : CLI Unity 1.3.0 (`%LOCALAPPDATA%\Unity\bin\unity.exe`), éditeur 6000.7.0f1 avec
  Windows Build Support (IL2CPP), licence Personal. Pas de SDK .NET sur ce PC (les tests `Core` tournent sur GitHub).

## Jalon en cours

**M6 : finitions et sortie** (GDD section 13), lancé le 15/12/2026 après la validation du M5 (sans essai à la main).
Plan validé : 1. menus et réglages ; 2. astuces ; 3. marqueurs Steam ; 4. graphismes et sons définitifs, Bustus
complet ; 5. accessibilité ; 6. performance ; 7. build de sortie, textes de la page Steam, revue du M6.
Questions ouvertes : source des graphismes et des sons (packs CC0, fournis par l'utilisateur ou faits dans Unity),
compte Steamworks et App ID (la page Steam et son paiement restent à l'utilisateur).

M6, étape 1 faite : **menus et réglages**.
- Réglages du joueur (`Core/Settings/GameSettings`, 4 tests) sauvegardés sur le PC (`Settings/SettingsStore`) :
  sensibilité, inverser l'axe vertical, langue (appliquée au prochain lancement), champ de vision (60 à 100°),
  réduire les effets de caméra (balancement, inclinaison, champ de vision du sprint, tremblements), qualité
  graphique (basse, moyenne, haute : `Settings/SettingsApplier` règle une copie de l'asset de rendu), plein écran ou
  fenêtré, volume général.
- Panneau Réglages à 4 onglets (`UI/SettingsView`), ouvert depuis le menu principal et la pause ; Échap ou Retour
  le ferme et sauvegarde.
- Touches remappables (`Player/PlayerControls`, partagées par le joueur et le panneau) : 17 touches, nom affiché selon
  le clavier (Z sur AZERTY), une touche déjà prise passe à l'ancienne touche de l'autre action, bouton « Touches par
  défaut ». Échap, la souris et la molette restent fixes.
- Menu pause (`UI/PauseView`, Échap) : Reprendre, Réglages, Quitter la partie ; le jeu continue, le joueur s'arrête.
  Échap ferme d'abord la boutique ou les réglages, sans ouvrir la pause dans la même image.
- Menu principal : boutons Réglages et Quitter ajoutés.
- Corrigé en passant : l'hôte lancé en ligne de commande (`-bwhost`, `-bwtraining`) avec Steam ouvert levait une
  erreur (salon Steam demandé avant d'être prêt).
- Vérifié dans l'éditeur (clavier simulé) : les 4 onglets, changement de touche avec échange, retour aux touches par
  défaut, champ de vision et qualité appliqués, pause ouverte et fermée, Échap dans la boutique puis dans les
  réglages, Quitter la partie ramène au menu ; build lancé en Entraînement sans aucune erreur ; 0 erreur,
  0 avertissement ; CI à 220 tests. **Non vérifié à la main** : glisser les curseurs, changer une touche au vrai
  clavier, plein écran ou fenêtré dans le build, langue après relancement.
- Reporté à l'étape 4 : volumes des effets, de la musique et de la voix de Bustus (pas encore de musique ni de voix ;
  tous les sons passent par le volume général). Le fond « deux Bustus face à face » du menu attend les graphismes.

M6, étape 2 faite : **les astuces**.
- 19 astuces courtes (`Core/Match/Tips`) : pioche, redresser son buste, cale, filet, cloche, socle renforcé, mort
  subite, coup à la tête, élan, accroupi au bord, vide, coéquipiers, ponts, rampes, or, objets rares, lancer chargé.
  Les chiffres viennent de `balance.json` (une astuce ne ment jamais après un réglage) et aucune ne cite une touche
  (elles sont remappables). Les 6 astuces déjà écrites au M1 sont reprises.
- Bandeau « Astuce » au-dessus de la barre (`UI/TipView`) dans le menu principal, le lobby et la préparation,
  une nouvelle toutes les 8 s (`match.tipEverySec`, nouvelle clé reportée dans le GDD), tirées d'un paquet mélangé
  sans répétition (4 tests).
- Les nombres s'écrivent à la française en français (1,5).
- Corrigé : l'horloge « Préparation 2:00 » ne s'affiche plus au-dessus du lobby (défaut connu du M5).
- Vérifié en réseau (client compilé à 100 ms) : astuces dans le menu, le lobby, la préparation, cachées au milieu de
  partie ; 0 erreur côté hôte et client ; CI à 224 tests. **Non vérifié à la main** : la lecture des astuces en jeu
  et en anglais.
- Choix fait sans demander : pas d'écran de chargement séparé (la scène est déjà chargée au menu) ; l'écran de menu
  et le lobby jouent ce rôle.

M6, étape 3 faite : **marqueurs Steam** (enregistrement de partie Steam, API Timeline).
- L'hôte signale les 6 moments du GDD 11.2 (`Match/MatchMoments`, un message réseau par moment) : chute d'un buste
  et sauvetage par le filet (mis en avant pour les clips), buste qui passe l'angle d'alarme (30°, l'humeur
  « terrifié »), adversaire envoyé dans le vide ou chute dans le vide, échange réussi, aimant qui attire de l'or.
  Les moments de joueur ne sont marqués que chez les joueurs concernés ; rien dans le lobby ni en Entraînement.
- Choix des icônes, priorités et textes dans `Core/Match/TimelineMarkers` (4 tests) ; textes `marker.*` en
  français et en anglais.
- `Network/SteamTimelineMarkers` (objet Services) : ajoute les marqueurs, indique à Steam si le joueur est au menu,
  dans le lobby ou en partie (couleur de la barre), et ouvre une « phase de jeu » par partie, avec le format.
  Sans Steam, il ne fait rien.
- Vérifié en réseau (hôte dans l'éditeur, client compilé à 100 ms) : 0 marqueur dans le lobby, 1 après une chute
  dans le vide, 2 de plus quand le buste orange crie puis tombe ; 0 erreur côté hôte et client ; CI à 228 tests.
  **Non vérifié** : filet, échange et aimant en jeu (même chemin de code) ; l'affichage réel dans la barre de
  l'enregistrement Steam (à regarder avec l'enregistrement de partie activé dans Steam, App ID de test 480).

M6, étape 4 faite : **graphismes et sons définitifs**. Choix de l'utilisateur laissé à Claude (15/12/2026) :
images faites dans Unity par le code (Bustus, légionnaires, statues et décor n'existent dans aucun pack), sons
tirés des packs Kenney CC0 (téléchargés avec son accord). Découpage : a. sons Kenney ; b. rendu (cel-shading,
contours, ciel selon la phase) ; c. Bustus complet et légionnaires ; d. décor des bases et du centre ; e. volumes
séparés et musique en couches.
- a. fait : 27 sons Kenney (Impact Sounds, Interface Sounds, Music Jingles) dans `Audio/Resources/Sfx/<Nom>/`,
  ramenés en mono et au niveau des anciens sons, une variante au hasard à chaque fois (jamais deux fois la même) ;
  licence dans `Audio/LICENSE_Kenney.txt`. Les autres sons (explosion, chute du buste, gong, cor, alarme, cri,
  arc, aimant…) restent générés par le code. Vérifié : les 27 se chargent dans l'éditeur, build sans erreur ni
  avertissement, lancée en Entraînement sans exception. **Non vérifié** : l'écoute (Claude n'entend pas) ; les
  sons ont été choisis sur leur nom et leur durée.
- b. fait : **rendu**. Shader `BustWars/Toon` (deux plages de lumière, ombres bleutées et lisibles, liseré de
  lumière sur les arêtes, occlusion ambiante, brouillard), contours dessinés à l'écran à partir de la profondeur
  et des normales (`BustWars/Outline`, passe plein écran sur les deux renderers URP, s'efface au loin), ciel en
  dégradé (`BustWars/SkyGradient`), brouillard de profondeur et bloom léger réservé aux éléments lumineux.
  `Editor/ToonRenderingSetup` (menu **Bust Wars > Apply Toon Rendering**) convertit les matériaux opaques ;
  les transparents (aperçus, verre, barrière) restent en URP Lit. Le ciel et le brouillard suivent les phases
  (`Match/PhaseAmbience` : ciel bleu, coucher de soleil, orage). Vérifié par captures dans l'éditeur (jour,
  coucher, orage), 300 à 400 images/s, build sans erreur ni avertissement, lancée sans exception. **Non vérifié** :
  le rendu en plein écran dans la build et sur un PC modeste.
- c. fait : **Bustus complet et légionnaires**, modelés par le code (`Editor/LowPolyModel`, maillages dans `Meshes/`).
  `Editor/BustusBuilder` : le modèle de Bustus, posé sur les mêmes zones de frappe qu'avant. `Bust/BustusFace` :
  expressions selon l'angle (hautain, inquiet, paniqué, terrifié), yeux qui suivent l'adversaire le plus proche,
  grimace, soupir, rire nerveux après le filet, nez écrasé sous la cloche, sueur et fissures en mort subite,
  ricanement du gagnant. `Audio/BustusVoice` : 9 voix en charabia générées par le code. `Bust/BustusShatter` : il se
  brise en gros morceaux à l'impact (entier s'il tombe dans le vide). Rien de plus sur le réseau.
  `Editor/LegionnaireBuilder` et `Player/LegionnaireLook` : légionnaire aux couleurs de l'équipe, marche, s'accroupit,
  tient son objet ; même taille que la zone de touche, seul le plumet dépasse.
  Vérifié en réseau (hôte dans l'éditeur, client compilé à 100 ms) : couleurs, marche, casse à l'impact, ralenti,
  remise debout ; 0 erreur côté hôte, 0 exception côté client ; build sans erreur ni avertissement. **Non vérifié** :
  l'écoute des voix ; l'écran du client (casse et visage vus de son côté) ; filet, soupir et cloche avec de vraies pièces.
- d. fait : **décor des bases et du centre** (`Editor/DecorBuilder`, appelé par la construction de l'arène). Le plan de
  jeu, les positions et les colliders d'avant ne changent pas : le décor les habille. Par base : forum pavé en ruine,
  mosaïque sous le socle, colonnade à moitié écroulée, temple rond (réapparition), fontaine au petit Bustus
  (générateur), étal à auvent rayé (boutique), porte aux deux têtes (pont), main de pierre (tremplin), cyprès et
  bannières ; marbre et lapis côté bleu, grès et terre cuite côté orange. Centre : statue du père en morceaux, tête
  escaladable, main ouverte sous l'objet rare. Îlots et nuages au loin. Les ruines solides sont en miroir exact.
  `Match/CliffCrumble` : morceaux de falaise qui tombent en mort subite (cosmétique, local à chaque machine).
  Vérifié : trajets réapparition, pont, centre, buste, boutique et tremplin parcourus par une sonde de la taille du
  joueur, des deux côtés ; les deux tremplins arrivent à 0,1 m de leur cible ; pièces d'or visibles autour de la
  fontaine ; hôte et client à 100 ms sans erreur, 190 images/s en orage avec les deux programmes, 330 seul ; build
  sans erreur ni avertissement (179 Mo). **Non vérifié** : escalade de la tête à la main (seules les hauteurs sont
  mesurées : 1,10 m puis 1,12 m pour un saut de 1,2 m), écran du client, pose de pièces contre les colonnes, PC modeste.
- e. fait : **volumes séparés et musique en couches**. Réglages > Son : effets, musique et voix de Bustus, en plus du
  volume général (un son témoin se joue quand on bouge effets ou voix). `tools/music.py` contient la partition et
  produit les 6 boucles (`Audio/Music/`, 4 Mo, aucun échantillon extérieur) : menu et lobby, 3 couches de partie de
  même longueur (légère, montée en tension, mort subite), victoire, défaite. `Audio/MusicPlayer` choisit et fond les
  couches sur chaque machine, sans rien de plus sur le réseau.
  Vérifié : menu, lobby, trois phases, passage de la boucle (couches calées à l'échantillon près), silence après la
  chute puis victoire, retour au menu, Entraînement ; curseurs ; hôte et client à 100 ms sans erreur ; build sans
  erreur ni avertissement (181 Mo). **Non vérifié** : l'écoute (Claude n'entend pas : seuls les accords, les niveaux et
  les raccords sont contrôlés), la boucle de défaite en jeu, les tests `Core` des volumes (ils tournent sur GitHub au
  prochain envoi).

M6, étape 5 faite : **accessibilité** (`docs/QUALITY.md`, section 7).
- Signe d'équipe en plus de la couleur : **anneau pour les bleus, losange pour les orange**, sur le torse et la cape des
  légionnaires, les bannières, les deux faces des pièces posées (blanc sur la porte d'équipe), les jauges, le lobby et
  l'écran de fin. Lauriers pointus pour le Bustus bleu, larges et ronds pour l'orange. Aucune zone de touche changée.
- Les **deux jauges** sont maintenant à l'écran (GDD section 5), bleue à gauche, orange à droite, avec « Ton buste » ou
  « Buste adverse » ; avant, seule celle du buste adverse était affichée. Reste de `docs/UI.md` à faire : le
  visage de Bustus et les icônes de défense sur les jauges.
- Nouveau réglage Image > « Réduire les flashs et clignotements » : plus d'éclairs ni de flash d'impact, bombe allumée
  fixe, jauge rouge fixe, bords rouges atténués, invulnérabilité à 2 clignotements par seconde. Même sans ce
  réglage, la jauge clignote à 2,5 fois par seconde au lieu de 4.
- Textes : plus petite taille passée de 15 à 19 (hors panneau de mise au point F1), boutique élargie, boutons en gras.
- Ragdoll : rien à réduire, seul le mannequin bascule, jamais la caméra d'un joueur.
- Vérifié : captures avec les deux équipes ; simulation des trois daltonismes (bleu et orange restent très
  séparés, écart de couleur de 105 à 138 contre 135 sans daltonisme) ; réglage mesuré en orage, buste à 32° ; hôte et
  client à 100 ms sans erreur ; build sans erreur ni avertissement (181 Mo). **Non vérifié** : avis d'une
  personne daltonienne ou photosensible, lecture sur un vrai écran 1080p ou 1440p, bombe et invulnérabilité à l'œil,
  écran du client.


M6, étape 6 faite : **performance** (budgets de `docs/QUALITY.md`, section 3).
- `tools/perf.ps1` et `Debug/PerfBench` mesurent la partie la plus chargée : 6 joueurs, 300 pièces, 50 caisses qui
  tombent, orage, vue sur toute la carte en 1080p.
- Sur ce PC (RTX 4070, Ryzen 5 5600), avant puis après : **171 puis 259 images/s** ; 1 % des images les plus lentes à 9,0 puis
  6,1 ms ; processeur 5,5 puis 3,8 ms. À 2 joueurs : 406 images/s.
- Corrigé : les générateurs d'or cherchaient les joueurs dans toute la scène à chaque image ; chaque bande et signe
  d'équipe était dessiné à part (425 puis 67 changements de matériau par image) ; 4 scripts allouaient de la mémoire à
  chaque image. Plus aucun de nos scripts n'alloue, sauf le panneau de mise au point (F1) ; le reste vient de FishNet.
- Images par seconde plafonnées à 144, ou à la fréquence de l'écran si elle est plus haute (avant : aucune limite).
- Chargement de la scène : 2,8 s (budget 10 s). Mémoire en Entraînement : environ 1,2 Go (PC visé : 8 Go).
- **PC modeste : estimation, pas une mesure.** Carte GTX 1060 prise 5 fois plus lente (environ 6 ms, jusqu'à 9) et
  processeur 2 fois plus lent (environ 8 ms) : les 60 images/s (16,7 ms) devraient tenir. À vérifier sur un vrai PC. La qualité
  basse ne change presque rien ici, car c'est le processeur qui limite.
- Build sans erreur ni avertissement (181 Mo) ; hôte et 5 clients, puis client à 100 ms, sans exception ; pièces
  identiques à l'œil. **Non vérifié** : PC modeste, partie longue de 30 min, tests `Core` (la cale lit maintenant une liste ;
  ils tournent sur GitHub au prochain envoi).

M6, ajout demandé par l'utilisateur : **nouvelle interface** (captures dans `docs/art/interface.png`).
- Style regroupé dans `UI/UiStyle` (couleurs, formes arrondies) et `UI/UiFactory` ; police Lilita One (licence OFL, copiée avec
  le build de sortie) ; boutons qui grossissent au survol, s'enfoncent et cliquent ; panneaux qui s'ouvrent en douceur.
- Images des objets et visages de Bustus photographiés dans Unity : menu **Bust Wars > Make Interface Pictures**, scène de
  l'arène ouverte (`Editor/ItemModels`, `Editor/UiPictureBuilder`), à relancer si un objet ou son visage change.
- Jauges : portrait de chaque Bustus, dont l'expression suit l'inclinaison. Boutique en cartes sur deux colonnes.
- **Deux bugs bloquants corrigés** : le lobby, la boutique et l'écran de fin ne recevaient aucun clic de souris (pas de
  `GraphicRaycaster` ; les tests automatiques passaient par script) ; la boutique ne montrait que 4 des 10 défenses.
- Vérifié par clics simulés à travers la vraie détection de souris : menu, réglages, boutique, lobby, lancement, fin, retour
  au lobby ; client à 100 ms avec le build de sortie, 0 erreur ; 6 joueurs : 239 images/s dans le pire cas.
- **Non vérifié** : à la main avec une vraie souris, en anglais, en 1440p ; son du survol et du clic ; titres de fin de partie affichés.
- Suite demandée par l'utilisateur : rendre le décor vivant (idées dans `docs/BRAINSTORM.md`).

M6, ajout demandé par l'utilisateur : **qualité d'image** (objectif : se rapprocher de Moon Sweepers ; avant et après dans
`docs/art/look_before_after.png`).
- Le shader `BustWars/Stylized` remplace `BustWars/Toon` : lumière progressive, ombres douces, reflets et grain propres à
  chaque matière (réglés par nom dans `Editor/RenderingSetup`, menu **Bust Wars > Apply Rendering**), vent sur les plantes et les
  bannières. Contours limités aux silhouettes et discrets. Bords chanfreinés lissés (`LowPolyModel`), colonnes et dômes ronds.
- Image : contraste et couleurs, bords lissés (SMAA), coins assombris, ombres de contact, ciel avec soleil et nuages fins.
- Décor : herbe, fleurs et cailloux (28 cm au plus, purement visuels), cyprès plus fournis, rochers sous le bord des îles.
- Vérifié : jour, coucher de soleil, orage, menu ; hôte et client à 100 ms avec le build de sortie, sans erreur ; builds sans
  avertissement (sortie : 125 Mo). 6 joueurs dans le pire cas : 247 à 274 images/s (259 avant l'ajout).
- **Non vérifié** : PC modeste (le shader calcule plus par pixel), lisibilité en vraie partie, casse du buste et pièces posées de près.
- Suite proposée : interface (police, icônes, panneaux, transitions), puis mains et impacts.

M6, étape 7 faite : **build de sortie, textes de la page Steam, revue de code du M6**.
- Revue du M6 : 10 constats, tous corrigés. Les plus visibles : les touches modifiées étaient perdues au redémarrage ; choisir
  le clic gauche comme touche relançait l'écoute ; les indications (boutique, construction) affichaient toujours E et R ;
  la souris se bloquait si l'hôte lançait la partie pendant qu'un joueur était dans les réglages ; le panneau de mise au
  point (F1) s'affichait dans un build de sortie.
- Menu principal : titre et les deux Bustus face à face devant la carte (avant : écran noir, et musique inaudible faute
  d'écouteur) ; l'interface de jeu reste cachée tant qu'on n'est pas en partie.
- Langue automatique : celle de Steam, comme le demande le GDD (avant : celle de Windows) ; sans Steam, celle de Windows.
- **Bust Wars > Build Release** : `unity/Builds/Release`, 109 Mo, arène seule, sans outils de développement, licences
  jointes. **Bust Wars > Make Icon** : icône du jeu (le Bustus bleu).
- `docs/STEAM.md` : textes français et anglais, images à fournir, déclaration IA proposée, marche à suivre.
- Vérifié : build sans erreur ni avertissement ; menu, Entraînement et partie rejointe à 100 ms avec ce build, journal sans
  erreur. **Non vérifié** : souris libérée, Alt+Entrée et Alt+F4 depuis les réglages à la main ; partie par Steam sur deux PC
  avec ce build ; tests `Core` (GitHub, au prochain envoi).
- À la charge de l'utilisateur : compte Steamworks, App ID, nom d'éditeur (le projet dit encore « DefaultCompany »),
  décision sur la déclaration IA, images de la page et bande-annonce.

- Défaut trouvé et corrigé : le buste tombé sur le côté restait appuyé contre une colonne sans se briser. Tombé et
  immobile 0,4 s, il se brise maintenant (vaut aussi contre un mur posé). Vérifié dans les 5 directions en Entraînement.
- Défaut trouvé et corrigé : un maillage régénéré gardait l'ancien découpage des couleurs (`LowPolyModel` réécrit
  maintenant le fichier sur place).
- Défaut trouvé et corrigé : les joueurs distants manquaient à `PlayerMotor.All`, donc sur l'hôte la porte d'équipe
  ne s'ouvrait pas pour un coéquipier distant. La liste est vérifiée ; la porte elle-même est à essayer à deux.

### M5 (validé le 15/12/2026)

**M5 : partie complète** (GDD section 13), lancé le 15/12/2026. M3 et M4 **validés par l'utilisateur sans essai à la
main** (à rattraper lors d'une vraie partie) ; M2 toujours à essayer sur deux PC.

M5, étape 1 faite : **les phases de la partie**.
- Règles (`Core/Match/MatchClock`) : fin de partie à la première chute de buste (l'autre équipe gagne, chrono arrêté),
  temps restant de préparation, saut à la phase suivante (outil de test), clients qui suivent l'hôte ; 3 tests.
- `Match/MatchDirector` (+ `Network/NetworkMatch`) : chrono tenu par l'hôte, envoyé environ chaque seconde, jamais
  en arrière chez un client (pas de bandeau en double) ; un joueur qui arrive en cours de partie ne voit pas de bandeau.
- Préparation (2 min) : barrière de verre autour de l'île centrale (`Match/PrepBarrier`), qui se dissout à la fin ;
  tremplins coupés ; construction limitée à sa base (`Match/BaseZone`, île de 24 × 30 m) ; générateurs et objets rares
  à l'arrêt.
- Montée en tension (15 min) : générateurs ×1,5, objets rares toutes les 60 s. Mort subite (25 min) : règles de
  `BustTilt` activées (pas de redressement, inclinaison ×2, socle renforcé sans effet) et fissures sur les socles.
- Interface : « Préparation 1:42 » sous la jauge, puis le temps écoulé (orange en tension, « Mort subite 25:04 » en
  rouge) ; 3-2-1 en grand avec un tic ; bandeaux « C'est parti ! », « Montée en tension ! », « Mort subite ! » avec
  gong, cor et alarme (sons provisoires).
- Ciel qui suit les phases (`Match/PhaseAmbience`, sans effet sur le jeu) : soleil orangé en tension, orage sombre
  avec éclairs en mort subite.
- Touche F9 (hôte, éditeur ou build de test) : phase suivante.
- Vérifié en réseau (client à 100 ms) : barrière qui bloque puis laisse passer, pose refusée sur le pont pendant la
  préparation puis acceptée, tremplin coupé puis actif, valeurs des générateurs et des objets rares par phase, coup de
  maillet à 14° en mort subite, chute en 3 coups, victoire bleue et chrono arrêté ; captures de la barrière et des
  fissures ; 0 erreur, 0 avertissement. Non vérifié : ressenti à la main, bandeaux et sons vus côté client, éclairs.
- Pas encore fait : la musique en couches (aucune musique dans le jeu pour l'instant).

M5, étape 2 faite : **la fin de partie**.
- Statistiques comptées par l'hôte (`Match/MatchStats`) pour les 10 titres de la section 11.2 : dernier coup au buste,
  inclinaison infligée et retirée, joueurs envoyés dans le vide (le dernier adversaire qui a frappé dans les 6 s,
  nouvelle valeur `match.voidCreditSec`), chutes, pièces posées et adverses détruites, or ramassé, coéquipiers
  poussés, coups donnés. Chaque source de coup (poing, armes, objets lancés, flèche, bombe, boule) dit qui l'a donné.
- Nom des joueurs : le nom Steam, sinon « Joueur N » (synchronisé par `NetworkPlayer`).
- Dès qu'un buste tombe : plus de contrôle. Ralenti de la chute (`Match/FallReplay`) : chaque machine enregistre la
  position des bustes, puis rejoue la chute (0,4 s avant, 1,6 s après) en 3 s, caméra qui tourne autour, bandes
  noires et « Ralenti ». Rien ne passe par le réseau.
- Écran de résultats (`UI/ResultsView`) : « Victoire ! » ou « Défaite… » aux couleurs de l'équipe gagnante,
  « L'équipe bleue gagne ! », puis les titres un par un avec un petit jingle. L'hôte a le bouton « Revanche », les
  autres « En attente de l'hôte… ». L'ancien bandeau « Victoire ! » du M1 est retiré.
- Revanche (même lobby, mêmes équipes) : chrono à zéro, bustes relevés, socles réparés, pièces et objets posés en
  cours de partie retirés, achats d'équipe et objets rares remis à zéro, joueurs soignés, renvoyés chez eux avec le
  stock de départ, statistiques effacées.
- Vérifié en réseau (client à 100 ms) : victoire bleue, titres envoyés au client, ralenti (capture), écran de
  résultats (capture), revanche complète puis deuxième fin de partie ; 0 erreur, 0 avertissement ; 1 test `Core`.
  Non vérifié : l'écran vu côté client, un vrai joueur qui pousse quelqu'un dans le vide.
- Reporté à l'étape 3 (lobby et formats) : « Revanche, équipes mélangées » et « Retour au lobby », car le jeu n'a pas
  encore d'écran de lobby ni de choix d'équipe.

M5, étape 3 faite : **le lobby et les formats**.
- En ligne, la partie s'ouvre sur le lobby (`UI/LobbyView`, docs/UI.md) : colonnes bleue et orange avec les noms,
  format 1v1, 2v2 ou 3v3 choisi par l'hôte, « Changer d'équipe », « Prêt » (coche verte), « Lancer la partie » pour
  l'hôte, et une ligne qui dit ce qui manque. Pendant le lobby, le chrono est arrêté et les commandes coupées.
- Règles (`Core/Match/LobbyRules`, 4 tests) : un arrivant rejoint l'équipe la moins remplie ; on ne change d'équipe que
  s'il reste de la place ; lancement si chaque équipe a au moins un joueur, aucune ne dépasse le format, et tout le
  monde est prêt (l'hôte l'est toujours). Équipes inégales permises dans la limite du format (2 contre 1 en 2v2).
- Nouvelles valeurs : `match.defaultTeamSize` 2 et `match.maxTeamSize` 3.
- L'équipe d'un joueur suit sa base (point d'apparition choisi par l'hôte, synchronisé par `NetworkPlayer`).
- Résultats : « Revanche », « Revanche, équipes mélangées » (tirage au hasard, équipes équilibrées à un joueur près)
  et « Retour au lobby ». Hors ligne, seul « Revanche » est proposé.
- Vérifié en réseau (client à 100 ms) : arrivée en lobby, refus de lancer tant que le client n'est pas prêt, changement
  d'équipe, limite du 1v1, lancement, victoire, revanche mélangée, deuxième victoire, retour au lobby ; capture du
  lobby ; 0 erreur, 0 avertissement. Non vérifié : les clics à la main, le lobby vu côté client, 3 joueurs ou plus.
- Le chrono « Préparation 2:00 » reste affiché au-dessus du lobby.

M5, étape 4 faite : **l'Entraînement** (GDD section 13).
- Bouton « Entraînement » dans le menu (et `-bwtraining` en ligne de commande) : une partie hébergée, donc des amis
  peuvent rejoindre par invitation Steam ou par adresse.
- Pas de lobby ni de chrono (« Entraînement » à la place de l'horloge), barrière baissée, générateurs, objets rares et
  trampolines actifs comme en milieu de partie ; F9 sans effet.
- Pas d'adversaire : tout le monde rejoint la base bleue. Boutique gratuite (tous les articles à 0, achats d'équipe
  compris). Un buste qui tombe se relève sur son socle après 3 s (nouvelle valeur `match.trainingBustResetSec`).
  Pas de ralenti ni d'écran de résultats.
- Vérifié en réseau (client à 100 ms) : mode actif chez l'hôte, client placé en bleu, maillet et socle renforcé
  achetés sans dépenser d'or, buste orange tombé puis relevé, capture ; 0 erreur, 0 avertissement ; 1 test `Core`.
  Non vérifié : à la main, et vu côté client.

M5, étape 5 faite : **revue de code du M5** (7 constats, tous corrigés).
- Important : l'état de la partie survivait à une déconnexion (la scène n'est pas rechargée). Après un Entraînement,
  « Héberger » donnait une partie sans chrono avec la boutique gratuite ; un client lâché par l'hôte gardait le lobby
  ou les résultats. Le directeur de partie est maintenant remis à zéro à chaque fin de connexion (vérifié).
- Revanche, retour au lobby et changement d'équipe refusés en Entraînement ; une revanche mélangée avec plus de
  joueurs que le format renvoie au lobby ; statistiques arrêtées dans le lobby et l'Entraînement ; lobby rafraîchi
  10 fois par seconde au lieu de chaque image ; nombre de lignes du lobby pris dans `maxTeamSize` ; textes de secours
  pris dans la localisation.
- Liste d'essais à la main ajoutée : « fin du M5 » dans `docs/PLAYTESTS.md`.
- Petits défauts visibles pendant le ralenti : le point du viseur et le bouton « Inviter des amis » restent affichés.

**M3 : combat et économie** (GDD section 13). M2 validé **provisoirement** le 15/12/2026 sur les tests en local :
la partie à 4 sur deux PC avec deux comptes Steam reste à faire (voir « Prochaine tâche »).

M3, étape 1 faite : points de vie, coups sur les joueurs, mort et réapparition.
- Règles : `Core/Combat/Knockback` (une projection de « N m » fait atterrir la cible à N m, toujours pareil),
  `MovementModel.StartKnockback` (pas de contrôle jusqu'à l'atterrissage, un nouveau coup remplace l'ancien) ; 6 tests.
- `Combat/PlayerVitals` sur chaque joueur : PV (`Core/Combat/PlayerHealth`), équipe (celle du point d'apparition),
  mort par les coups (inventaire lâché en piles qui gardent leur quantité) ou par le vide (inventaire perdu),
  retour à la base après 5 s, 2 s d'invulnérabilité (le corps clignote) qui s'arrêtent dès qu'on frappe ou lance.
  Pas de dégâts entre coéquipiers, mais la projection reste. `Network/NetworkVitals` : état et annonces pour tous.
- Coups : poing (5 PV, ×1,5 à la tête), caisse lancée (15 PV) et brique (10 PV) à partir de 6 m/s, projection 4 m.
- Interface : barre de vie en bas à gauche (rouge quand elle est basse, partie perdue en blanc qui se vide),
  éclair rouge au bord de l'écran, « Invulnérable », écran « K.-O. ! » / « Tombé dans le vide ! » avec compte à rebours.
- Sons provisoires : douleur, coup sur un joueur, K.-O., retour en jeu.
- Nouvelles valeurs dans `balance.json` (`combat`) : angle de projection, hauteur de la tête, vitesse minimale
  et projection des objets lancés.
- Vérifié en réseau (client à 100 ms) : 20 coups de poing = K.-O., piles lâchées (7 caisses, 12 briques) et
  ramassées d'un coup, réapparition après 5 s, chute dans le vide = inventaire perdu, caisse lancée = 15 PV et
  3,9 m de projection ; interface vue en capture d'écran ; 0 erreur, 0 avertissement. Non vérifié : ressenti à la
  main (force des projections, lisibilité), invulnérabilité vue côté client, coup de poing donné par un client.

### M2 (validé provisoirement)

M1 validé par l'utilisateur le 14/12/2026.

M2, étape 1 faite (réseau local, sans Steam) : FishNet 4.7.5 (paquet git figé), transport Tugboat.
- `Network/ConnectionMenu` : « Héberger une partie » / « Rejoindre » + adresse (textes traduits) ;
  lancement en ligne de commande `-bwhost` ou `-bwjoin 127.0.0.1` pour les tests.
- Joueur = prefab réseau `Prefabs/Player.prefab` (NetworkObject + NetworkTransform piloté par son propriétaire),
  apparition sur la base bleue puis orange (`PlayerSpawner`) ; `PlayerRigToggle` n'active caméra, commandes et
  interface que pour le joueur local ; les autres voient une capsule avec visière.
- Interface (barre, viseur, messages) liée au joueur local au moment où il apparaît (`Network/LocalPlayer`).
- Vérifié : hôte dans l'éditeur + version Windows qui rejoint en 127.0.0.1 ; 2 joueurs, aucune erreur des deux
  côtés ; client fermé brutalement retiré par l'hôte, la partie continue.
M2, étape 2 faite : **l'hôte arbitre le monde**.
- `Network/Net` : « cette machine décide-t-elle ? » (hors réseau ou hôte), apparition / disparition pour tous.
- Caisses, planches, briques, buste et mannequin sont des objets réseau ; leur physique ne tourne que chez l'hôte,
  les clients suivent (`NetworkItem`, `NetworkBust`, `NetworkDummy`, NetworkTransform piloté par l'hôte).
- `Network/PlayerActions` : ramasser, lâcher, lancer, frapper, pousser le buste = demandes à l'hôte, qui applique
  les mêmes règles qu'hors réseau (méthodes `Authority…`) et renvoie l'inventaire au joueur (`PlayerInventory.SetSlot`).
- Impacts, « paf », cri du mannequin, coups et chute du buste, « Victoire ! » relayés à tous ; jauge synchronisée.
- Outils d'éditeur : re-sérialisation FishNet automatique (identifiants de scène, liste des prefabs réseau).
- Vérifié par le CLI (hôte) : objets présents au démarrage, ramassage via l'hôte, poing (2,15 m), ragdoll, buste
  +2° par caisse, lancer contre un mur refusé, caisse dans le vide supprimée ; client Windows qui rejoint sans erreur.
  **Non vérifié** : actions faites depuis le client (je ne peux pas piloter ses touches) ; à tester à deux.
M2, étape 3 faite : **déplacements contrôlés par l'hôte, prédits par le joueur** (FishNet replicate / reconcile).
- `Network/PredictedMotor` : à chaque tick (60 Hz), le joueur envoie ses touches et bouge tout de suite ; l'hôte
  rejoue les mêmes touches avec `PlayerMotor.Simulate` et renvoie l'état vrai (`MovementModel.GetState/SetState`,
  testé) ; le joueur s'y recale et rejoue ses touches plus récentes. Plus de NetworkTransform sur le joueur.
- Chute dans le vide et tremplins décidés dans la simulation (hôte et client d'accord) ; `FallRespawn` et `LaunchPad`
  ne font plus que les effets. Sons et effets jamais rejoués pendant une correction.
- Corps et caméra sous `Graphics`, lissés entre deux ticks (rotation du joueur local non lissée : la souris ne traîne pas).
- Tests : `-bwlatency 100` (latence simulée) et `-bwautowalk 3` (avance seul, versions de développement).
- Vérifié : client à 100 ms de latence qui avance, vu par l'hôte à 6 m/s, tombe du bord et réapparaît au même endroit
  des deux côtés ; tremplin, chute, ramassage, buste côté hôte ; scène hors réseau intacte ; aucune erreur.
  **Non vérifié** : la sensation à la main côté client avec latence (corrections visibles ?).

M2, étape 4 faite : **Steam**.
- Steamworks.NET 2025.165.0 (paquet git figé) ; FishySteamworks 4.1.1 intégré en source dans
  `Assets/ThirdParty/FishySteamworks` (licence BSD, le paquet git de cette version ne contient pas le code).
- `Network/SteamSession` : démarre Steam (App ID 480 via `steam_appid.txt`) ; sans Steam, le jeu reste en réseau local.
- `Network/SteamLobby` : lobby « amis seulement » de 6 (3v3, `network.maxPlayers`), bouton « Inviter des amis » (overlay Steam), rejoindre depuis
  l'invitation ou la liste d'amis (`+connect_lobby`), connexion à l'hôte par son SteamID via le relais Steam.
- Le NetworkManager utilise `Multipass` (Tugboat + FishySteamworks) : l'hôte écoute en local et sur Steam.
- Vérifié : Steam démarre (éditeur et version Windows), lobby créé, bouton d'invitation affiché, client local qui
  rejoint ; aucune erreur. **Non vérifiable seul** : invitation et connexion par Steam (il faut un 2e compte Steam
  sur un 2e PC ; Steam refuse de se connecter à soi-même).
- Pour tester une version Windows hors Steam en développement : copier `unity/steam_appid.txt` à côté de l'exe.

### Revue de code du M2 (15/12/2026) : 10 points, tous corrigés
- Jonction Steam : réponse du lobby vérifiée (plein, fermé, refusé) et hôte inconnu refusé, avec un message.
- Lobby créé seulement si le serveur Steam a démarré ; invitation acceptée en pleine partie refusée avec un message.
- Boutons Héberger et Rejoindre désactivés pendant une connexion (plus d'erreurs au double clic).
- Arrêt propre : réseau, transport Steam et lobby fermés avant l'arrêt de Steam (plus d'erreur en quittant).
- 3 points d'apparition par base, à 2,5 m d'écart, pris dans l'ordre bleu, orange, bleu…
- Poussée du buste calculée par l'hôte à partir du déplacement qu'il simule déjà : plus de message réseau, rien à tricher.
- L'hôte vérifie le délai du coup de poing ; un lancer refusé par l'hôte est signalé au joueur (« Trop près d'un mur »)
  et l'objet quitte la main tout de suite chez le client (pas de double lancer).
- Un joueur qui arrive après la chute d'un buste voit quand même la victoire.
- Nouvelle section `network` de `balance.json` : joueurs max, fréquence réseau, portée des actions, tolérance du délai.
- Vérifié : hôte avec Steam, client à 100 ms (marche, chute, réapparition), poussée chez l'hôte, scène hors réseau ;
  console à 0 erreur et 0 avertissement, y compris en quittant. Non vérifié : jonction Steam d'un PC à l'autre.

M3, étape 2 faite : **les armes**.
- `Combat/MeleeAttack` (remplace `HandAttack`) : main, pioche, batte, maillet. Chaque arme a une courte préparation
  visible (`windupSec`), une portée (`rangeM`) et un délai, dans `balance.json`. Le coup part dans la direction visée
  à la fin de la préparation.
- Contre le buste (`Core/Combat/WeaponRules`) : maillet en haut = gros coup, en bas = coup au socle, batte = coup léger,
  pioche = rien (elle sert aux constructions).
- `Combat/BowAttack` + `Arrow` : clic gauche = tir rapide, clic droit maintenu = tir chargé ; une flèche prise à chaque tir
  (« Plus de flèches » sinon). La flèche vole en courbe (pilotée par l'hôte), se plante puis disparaît après 6 s.
- `Combat/HeldItemView` : l'objet en main est visible (vue à la première personne pour soi, au côté du corps pour les autres),
  avec la préparation, le coup et la tension de l'arc. L'hôte partage l'objet tenu.
- L'hôte vérifie la portée et le délai propre à chaque arme. Les armes et les flèches ont un objet au sol (elles tombent à la mort).
- Sons provisoires : pioche, batte, maillet, tension et tir de l'arc, flèche plantée. **F7** donne toutes les armes et 20 flèches
  (en attendant la boutique).
- Vérifié en réseau (client à 100 ms) : pioche −10 PV, batte −20 PV et projection, maillet sur le buste (7° en haut, 4° au socle),
  pioche sans effet sur le buste, flèche chargée −34 PV et 19 flèches restantes ; scène hors réseau ; console et client
  sans erreur. **Non vérifié** : les sensations à la main, un coup ou un tir lancé par un client (seul l'hôte a été piloté).

M3, étape 3 faite : **l'économie**.
- `Core/Economy/Shop` : catalogue du comptoir (Armes, Objets, Équipe) avec les prix de `balance.json`, et la raison d'un
  article grisé (or manquant, inventaire plein, déjà acheté). Les défenses et le ventilateur arriveront avec la construction (M4).
- Générateurs (`Economy/GoldGeneratorView`) : une pièce d'or physique jaillit à leur rythme (6 s ÷ joueurs de l'équipe,
  ×1,5 une fois amélioré ; centre toutes les 2 s). Pause quand 25 pièces traînent autour (performances).
- Or (`Economy/PlayerWallet`) : ramassé en marchant dessus, premier arrivé premier servi ; son de pièce et compteur qui
  grossit à droite de la barre. Stock de départ : 10 or et 4 planches par joueur.
- Boutique (`Economy/PlayerShopper`, `UI/ShopView`) : E en visant son comptoir (« E : boutique »), clic pour acheter,
  E ou Échap pour fermer, se ferme si on s'éloigne. L'hôte vérifie la distance au comptoir, l'or et la place.
- Achats d'équipe (`Economy/TeamEconomy`, partagés en réseau) : générateur amélioré et socle renforcé, annoncés à l'équipe.
- Vérifié en réseau (client à 100 ms) : stock de départ des deux côtés, générateurs à 6 s puis 4 s après amélioration,
  achat de l'hôte (batte, refus trop loin, refus or manquant), socle renforcé appliqué au buste, achat envoyé par le client
  (caisse, 10 → 8 or), interface capturée ; scène hors réseau ; aucune erreur. **Non vérifié** : les sensations à la main
  (ramassage, clics dans la boutique avec la vraie souris).

M3, étape 4 faite : **les objets rares**.
- Piédestal central (`Match/RarePedestal`) : un objet tiré au hasard toutes les 90 s, compte à rebours seulement quand
  le piédestal est vide ; annonce à tous (« Objet rare au centre : Bombe à retardement ! ») et jingle. **F8** en fait apparaître un.
- Bombe (`Combat/TimeBomb`) : lancée ou lâchée (G), elle s'allume (clignote de plus en plus vite, ne se ramasse plus) et
  explose après 3 s : 50 dégâts et 12 m de projection dans 4 m (coéquipiers seulement poussés), +12° sur un buste à moins de 2 m.
- Boule de bowling (`Combat/BowlingBall`) : clic gauche, elle roule devant soi ; 20 dégâts et 8 m de projection sur chaque
  joueur touché, +6° sur le buste ; pas de sprint en la tenant ; disparaît après 10 s d'arrêt.
- Aimant (`Combat/PlayerMagnet`) : clic gauche, usage unique ; 5 s à attirer les objets libres à moins de 10 m (pièces
  comprises), étincelles rouges et bourdonnement visibles par tous.
- Boule d'échange (`Combat/SwapBall`) : lancée ; le premier joueur touché échange sa place avec le lanceur ; sinon elle se perd.
- Vérifié en réseau : piédestal et annonce, bombe (−50 PV, projection, +12° sur le buste), boule d'échange (places
  échangées), boule de bowling (−20 PV, projection, +6° sur le buste), aimant (9 pièces attirées et ramassées) ; scène hors
  réseau ; aucune erreur. **Non vérifié** : les sensations à la main, un objet rare utilisé par un client (seul l'hôte a été piloté).
- Corrigé : l'annonce des achats d'équipe ne s'affichait pas (objet réseau de la scène encore inactif au démarrage du HUD).

Le M3 est complet côté code.

Revue de code du M3 (8 points, tous dans les objets rares) corrigée :
- la boule de bowling ne disparaît plus au bout de 10 s si personne ne l'a lancée (piédestal, lâchée, mort) ;
  une boule arrêtée ne fait plus de dégâts ;
- un objet rare qui heurte un buste ne le fait plus pencher comme un objet lancé (la bombe ne compte qu'une fois) ;
- le son de la boule qui roule est entendu par tous ;
- l'aimant s'arrête à la mort de son porteur ;
- sa propre bombe ne fait que projeter son lanceur (comme un coéquipier) ;
- pas de sprint dès que la boule est dans l'inventaire (pas seulement en main) ;
- les effets des objets rares passent par le piédestal (qui ne disparaît jamais) au lieu de l'objet qui disparaît
  dans la même image. **Non vérifié à l'œil côté client** (aucune erreur dans son journal).

**Décor vivant** (16/12/2026, liste entière validée par l'utilisateur, GDD v1.23, images dans `docs/art/life.png`) :
- Un petit script par élément dans `Scripts/Ambient/`, posés par `Editor/LifeBuilder` ; matière lumineuse `Shaders/Glow`.
  Rien n'a de collision et rien ne passe par le réseau.
- Défaut trouvé et corrigé (plus ancien) : quitter une partie pendant l'orage laissait le menu dans l'orage ; le ciel
  était sur l'objet réseau, que la déconnexion désactive. Il a maintenant son propre objet.
- Vérifié : captures de jour, au coucher et pendant l'orage ; envol, poussière, pluie et vent mesurés ; flash coupé par
  l'option ; partie jusqu'à l'orage avec un client à 100 ms, aucun message d'erreur ; builds sans erreur ni avertissement.
  6 joueurs : 430 images/s carte vide (485 avant), 221 pendant l'orage avec 300 pièces (239 avant dans le pire cas).
- **Non vérifié** : les sons à l'oreille, le rendu en mouvement, un PC modeste.

**Mains et impacts** (16/12/2026, demandés par l'utilisateur, GDD v1.24) :
- `Combat/FirstPersonHands` : deux bras à la couleur de l'équipe. Une pose par objet (position, prise, élan, frappe),
  écrite par `Editor/HandsBuilder` et réglable dans l'inspecteur. Inertie de visée, pas, chute, sprint et recul devant un
  mur ; « Réduire les effets de caméra » les réduit. `HeldItemView` garde le temps des gestes pour les deux vues.
- Les modèles de l'interface (`Editor/ItemModels`) servent aussi en main et au sol, à la place des cubes ; les collisions
  n'ont pas changé. Les pièces de construction se voient en main. Lancer, poser et utiliser un objet rare ont un geste, vu par tous.
- `Feel/ImpactFx` refait : étoile, étincelles, onde au sol, volutes et éclats (`Shaders/Fx`).
- Vérifié : captures de chaque objet et des coups, partie avec un client à 100 ms (coup de maillet, tir, bombe), aucun
  message d'erreur, builds sans erreur. 6 joueurs : 425 images/s carte vide (430 avant), 190 pendant l'orage (221 avant).
- Un avertissement est apparu pendant un build Client et n'est pas revenu au suivant ; son texte n'a pas été relevé.
- **Non vérifié** : le ressenti des gestes en jouant, la lisibilité du gros maillet en combat, un PC modeste.

**Images Steam** (16/12/2026, `docs/STEAM.md` section 3) : bannières, capsules, logo et 6 captures par langue dans `docs/steam/`.
- `Editor/SteamArtBuilder` photographie les deux Bustus, `tools/steam_art.py` pose le logo et fait les tailles.
- Défaut trouvé pendant les captures et corrigé : les mains prenaient parfois le corps du joueur pour un mur, et l'arme
  restait reculée, trop près de l'œil. Vérifié au bord d'une colonne (elle recule) et à découvert (elle ne recule plus).
- Les captures sont mises en scène par script : à remplacer par de vraies parties. La bande-annonce reste à faire.

## Prochaine tâche

**Validation du M6 par l'utilisateur** : toutes les étapes sont faites. Il reste à jouer à la main : les nouveaux sons et les voix
de Bustus, la liste « fin du M5 » de `docs/PLAYTESTS.md` (de préférence à deux, sur deux PC), un PC modeste, puis les
points de `docs/STEAM.md` (compte Steamworks, nom d'éditeur, bande-annonce).

**M4 (construction)**, lancé à la demande de l'utilisateur avant la validation du M3 à la main. Plan proposé :
1. Pose : planche, plateforme, rampe, mur en pierre ; onglet « Défenses » de la boutique ; aperçu fantôme vert ou
   rouge avec la raison sous le viseur ; orientation automatique (R pour corriger) ; accroche à la grille et aux
   pièces voisines ; les 3 garde-fous ; pose décidée par l'hôte et synchronisée ; son et petit écrasement.
2. Résistance et destruction : dégâts de chaque source (section 9, bombe en zone), fissures selon les PV, morceaux
   physiques et fracas, place libérée dans la limite de 150 ; performances avec 2 × 150 pièces.
3. Défenses à effet : porte d'équipe, sol glissant, trampoline éjecteur, ventilateur.
4. Défenses du buste : cale (planche contre le socle), cloche de verre, filet de sécurité (règles déjà dans `BustTilt`).
5. Tests en réseau, puis revue de code du M4.
Les critères de rendu du GDD v1.20 (section 11) s'appliqueront avec les vrais graphismes (M6), sauf demande contraire.

Toujours à faire : validation du M3 à la main, et du M2 sur deux PC.

M4, étape 1 faite : **la pose**.
- Planche, plateforme, rampe et mur en pierre s'achètent dans l'onglet « Défenses » (la planche y passe) et se
  posent depuis la barre : aperçu transparent vert ou rouge, raison sous le viseur (« Trop près d'une réapparition,
  d'une boutique ou d'un tremplin », « Trop haut », « Limite de 150 pièces atteinte », « Quelque chose gêne »), clic gauche pour poser,
  R pour pivoter d'un quart de tour. La planche se lance toujours au clic droit.
- Accroche : grille de 1 m, orientation face au regard par quarts de tour ; viser le côté d'une pièce pose la suivante
  juste à côté, au même niveau (ponts, murs en ligne) ; viser le dessus pose par-dessus.
- Pièces statiques, construites à partir de `balance.json` (`building`), avec une bande aux couleurs de l'équipe ;
  elles tombent en place avec un petit écrasement et un choc bois ou pierre, vus et entendus par tous.
- Au sol (achat, G, mort), une pièce non posée est un petit « kit » qui se ramasse.
- Vérifié en réseau : plateformes côte à côte, rampe sur une plateforme, refus près d'une réapparition, trop haut, sur
  un joueur ou une pièce ; pose par le client (équipe orange) ; hors réseau ; aucune erreur. **Non vérifié** : le
  confort à la main (accroche, aperçu côté client).

M4, étape 2 faite : **résistance et destruction**.
- Chaque pièce a sa résistance (section 9) ; dégâts de chaque source : main 1, flèche 2, brique ou caisse lancée fort 2,
  batte 3, maillet 10, pioche 15, boule de bowling 10 (une fois par pièce et par lancer), bombe 60 dans son rayon.
- Une pièce abîmée se fissure (traits sombres de plus en plus nombreux) et fonce ; chaque coup fait un craquement et des
  éclats. À zéro, elle disparaît aussitôt pour les règles (plus comptée dans les 150, plus de collision), éclate en
  8 morceaux physiques locaux (2,5 s) avec un fracas bois ou pierre.
- Vérifié en réseau : mur en pierre cassé en 4 coups de pioche (75 %, 50 %, 25 %, 0), bombe qui casse un mur et une
  plateforme d'un coup, fissures visibles ; aucune erreur chez l'hôte ni le client. **Non vérifié** : flèche, brique et
  boule de bowling contre une pièce (branchés, pas testés), sensation du fracas à la main.

M4, étape 3 faite : **porte d'équipe, sol glissant, trampoline éjecteur, ventilateur** (onglet Défenses).
- Règle commune (décision de conception) : une défense à effet agit **dans le sens où regardait celui qui l'a posée**
  (R pour corriger). Porte, sol glissant et trampoline n'agissent que sur l'équipe adverse ; le ventilateur souffle sur tous.
- Porte (`Building/TeamDoor`) : montants et linteau bloquent tout le monde ; le battant ignore le corps des coéquipiers
  (sur chaque machine) et se replie quand un coéquipier approche (2 m), avec un petit bruit.
- Sol glissant, trampoline, ventilateur : effet sur les joueurs calculé **dans la simulation du mouvement**
  (`Building/DefenseField`, appelé par `PlayerMotor`), donc l'hôte et le client prédit sont d'accord.
  Sol glissant : poussée de 4 m/s, l'adversaire ne garde que 30 % de son contrôle, flèches au sol, son de glissade.
  Trampoline : projection de 10 m à 55°, « boing » et écrasement vus par tous. Ventilateur : 4 m/s sur les joueurs,
  25 m/s² sur les objets libres (hôte), portée 6 m, bloqué par toute pièce entre lui et la cible (une planche) ;
  pales qui tournent, souffle en boucle, bouffées d'air le long du flux. Le buste n'est jamais poussé.
- Valeurs dans `balance.json` (`building` et nouvelle section `defenses`), reportées dans la section 15 du GDD, à régler en test.
- Vérifié en réseau (client à 100 ms) : l'adversaire bute sur la porte bleue, le joueur bleu passe ; l'adversaire
  glisse de 1,5 m hors du sol glissant, le joueur bleu reste immobile dessus ; l'adversaire sur le trampoline est
  projeté de 10 m (et tombe dans le vide depuis ce bord) ; le ventilateur pousse un joueur de 2 m en 0,5 s, plus rien
  au-delà de 6 m ni derrière une planche ; capture correcte ; aucune erreur chez l'hôte ni le client.
  **Non vérifié** : la caisse poussée par le ventilateur (disparue de la zone, sans doute tombée), le ressenti à la main,
  le « boing » entendu par un troisième joueur.

M4, étape 4 faite : **cale, cloche de verre, filet de sécurité** (règles déjà dans `Core/Bust/BustTilt`, branchées sur le jeu).
- Cale : une planche visée sur un socle (ou au sol à moins de 1,2 m) se colle d'elle-même contre lui, par huitièmes de
  tour, avec l'indication « Cale : le buste penche deux fois moins de ce côté ». Le buste compte toute planche au contact
  de son socle (`BustController.RefreshDefenses`, à chaque pas physique, chez l'hôte).
- Cloche et filet : pas de visée, ils s'accrochent au **buste de son équipe** (cloche par-dessus, filet au bord du vide
  derrière le socle) si on est à moins de 8 m ; sinon refus « À poser près du buste de ton équipe » (`placement.NotNearOwnBust`).
  L'hôte recalcule toujours la place lui-même. Une seule cloche par buste ; pas de pose si un joueur serait enfermé.
- Cloche : verre transparent, prend les coups à la place du buste ; tant qu'elle tient, le buste ne penche pas ; la bombe
  qui la casse ne fait pas pencher le buste (section 9).
- Filet : à 35°, il est consommé (il casse sous les yeux de tous, son grave, gros impact, message « Filet de sécurité ! »)
  et le buste revient à 20°.
- Vérifié en réseau : maillet vers la cale +3,5° au lieu de +7° (de l'autre côté +7°) ; cloche refusée de loin, posée de
  près ; buste à 0° sous la cloche, maillet qui abîme la cloche (75 %), bombe qui la casse sans pencher le buste, puis +7°
  au coup suivant ; filet au bord du vide, 5e coup de maillet → filet consommé, buste à 20°, plus de filet ensuite ;
  capture correcte ; aucune erreur chez l'hôte ni le client. **Non vérifié** : la pose à la main (aperçu de la cale et
  de la cloche), le message vu côté client.
- Le socle de la carte est toujours construit avec des tailles en dur (3 m × 1 m) qui doivent rester égales à
  `pedestalRadiusM` et `pedestalHeightM`.

M4, étape 5 : **revue de code du M4** (10 constats), 9 corrigés :
- un clic pour poser une pièce (autre qu'une planche) donnait aussi un coup de poing ;
- la porte d'équipe pouvait journaliser une erreur par image (joueur mort, porte cassée) ;
- un filet cassé par une bombe ne sauve plus le buste dans la même explosion (règle choisie, à confirmer) ;
- cloche refusée par un joueur contre la vitre : raison claire « Un joueur est sur la cloche : écartez-vous du buste » ;
- une cloche abîmée garde sa transparence ; son de glissade correct après une correction réseau ;
- cloche ou filet sur une carte sans buste : refus affiché ; commentaires en anglais ;
- tolérances de cale et d'accroche passées dans `balance.json` (`wedgeContactM`, `bustPieceAttachM`).
- Revérifié en réseau : porte, sol glissant, cale, cloche, filet, filet cassé par une bombe (le buste tombe), aucune erreur.
- Choix de conception validés par l'utilisateur et reportés dans le GDD v1.21 (section 9) : sens de poussée des
  défenses, valeurs du sol glissant, du trampoline et du ventilateur, portée de 8 m, filet cassé par une bombe.
- **M4 codé, en attente de validation à la main** (critères du jalon, GDD section 13).

**Validation du M2, à faire plus tard** (toi, avec un ami) : partie à 4 sur deux PC avec deux comptes Steam ; l'hôte invite par le
bouton, l'ami accepte ; vérifier déplacements, objets, buste, départ d'un client et de l'hôte ; noter la session
dans `docs/PLAYTESTS.md`. La revue de code de fin de jalon est faite ; ensuite, passage au M3 (combat et économie).
Installer le SDK .NET 8 pour relancer `dotnet test` en local.
À confirmer en test : les 3 corrections d'équilibrage de la v1.6 (section 17 du GDD).
En attente d'avis : glissade, sprint automatique, pose en ligne (`docs/BRAINSTORM.md`).

## Décisions récentes

- 15/12/2026 : M5 validé par l'utilisateur sans essai à la main (liste « fin du M5 » à jouer plus tard) ; le M6 commence.

- 15/12/2026 : construction : avec une pièce en main, clic gauche pour poser, clic droit maintenu pour lancer (la
  planche) ; grille de 1 m, pivot par quarts de tour, portée de 6 m ; une pièce gênée par un joueur, le buste, le
  rocher ou une autre pièce est refusée, les objets au sol sont simplement poussés ; la règle de la préparation
  attend les phases (M5).

- 15/12/2026 : bombe : 12 m de projection (« très forte », comme le maillet) ; la boule de bowling roule à 14 m/s ;
  l'aimant tire les objets à 9 m/s ; un objet lâché avec G n'active pas la boule d'échange (seulement un vrai lancer).
- 15/12/2026 : l'or se ramasse en marchant dessus ; un générateur s'arrête tant que 25 de ses pièces traînent ;
  stock de départ donné dès l'arrivée en attendant la phase de préparation (M5) ; nouvelles clés `economy` dans `balance.json`.
- 15/12/2026 : chaque arme de corps à corps a une préparation visible (0,12 à 0,35 s) avant le coup ; la pioche ne pousse pas le buste.
- 15/12/2026 : M2 validé provisoirement (l'utilisateur n'a pas de 2e PC sous la main) ; le M3 commence.
- 15/12/2026 : une projection est un petit vol sans contrôle (angle fixe, 30°) ; un joueur invulnérable n'est pas projeté.

- 15/12/2026 : lobby à 6 joueurs (3v3 possible) ; la poussée du buste est calculée par l'hôte, sans message du client.

- 14/12/2026 : M1 validé (« c'est pas mal »). M2 avec FishNet + FishySteamworks ; tests d'abord en local (pas de 2e PC ni 2e compte Steam pour l'instant).
- 14/12/2026 : M2 par étapes : joueurs pilotés par leur propriétaire d'abord, puis objets et buste arbitrés par l'hôte, puis prédiction, puis Steam.

- 14/12/2026 : M1 sans assets : sons provisoires synthétisés par le code, effets en particules simples, interface uGUI générée par le code (vraie interface au M6).
- 14/12/2026 : épaules du buste plus larges que le socle (3,6 × 3,4 m) pour pouvoir le pousser depuis le sol ; à revoir avec le modèle de Bustus.
- 14/12/2026 : micro-arrêt par ralenti du temps local, valable en solo seulement ; au M2 il devra devenir un arrêt d'image côté client.
- 14/12/2026 : lancer rapide 9 m/s (portée ~5 m à plat), lancer chargé jusqu'à 22 m/s ; ragdoll dès 14 m/s.

- 14/12/2026 : chute dans le vide au M1 = retour immédiat au départ avec fondu (pas de mort ni de délai, les PV arrivent au M3) ; section `arena` ajoutée à `balance.json`.

- 14/12/2026 : Unity 6000.7.0f1 LTS retenu ; projet local (pas de lien Unity Cloud, pas de télémétrie) ; Cinemachine non ajouté (`CameraFeel` suffit).
- 14/12/2026 : `Core` sans champs statiques (règle UAL0010 de Unity 6.7, qui exigerait un attribut Unity).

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

Aucun connu.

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

### 14/12/2026 (soir) : installation de Unity et création du projet
- CLI Unity installé (script officiel relu avant exécution), connexion au compte Unity, licence Personal, éditeur 6000.7.0f1 + IL2CPP.
- Piège rencontré : l'application Claude (MSIX) redirige les écritures dans `AppData` ; les commandes Unity qui
  touchent au profil ont été lancées depuis le panneau Terminal. L'installation de l'éditeur demande l'autorisation administrateur Windows.
- Projet URP local créé, réglages recopiés dans `unity/`, scène de test générée.
- Unity 6.7 signalait 6 avertissements UAL0010/UAL0013 (champs statiques) : corrigés, console propre.
- Vérifié par le CLI : compilation, chargement de `balance.json` en Play, joueur au sol. Non vérifié : les sensations
  à la main, et `dotnet test` (pas de SDK .NET sur ce PC).

### 14/12/2026 (soir, suite) : M1 étapes 1 et 2
- Étape 1 vérifiée : `walkSpeed` passé à 7,5 dans le JSON est bien lu en Play (valeur remise à 6).
- Étape 2 : arène grise générée par un outil d'éditeur, retour au départ après une chute (son + fondu + nuage).
- Défaut trouvé et corrigé : petit trou aux coins du pont, au bord (polygonal) de l'île centrale ; dalle de jonction ajoutée.
- Outils d'éditeur partagés : `GreyboxKit` (cubes, cylindres, matériaux) et `PlayerRigBuilder` (joueur câblé).
- 94 tests `Core` au vert sur GitHub. Non vérifié : ressenti en jeu (fondu, sons, temps de course).

### 15/12/2026 : revue du M4, GDD v1.21 et M5 étape 1
- Revue du M4 : 10 constats, tous traités (dont le clic de pose qui frappait aussi et la porte qui pouvait
  journaliser des erreurs). Règles de défense validées par l'utilisateur et reportées dans le GDD v1.21.
- M3 et M4 validés par l'utilisateur sans essai à la main ; M5 lancé.
- M5 étape 1 : phases de la partie (préparation, milieu, tension, mort subite), fin de partie à la chute d'un buste.
- M5 étape 2 : fin de partie (statistiques et titres, ralenti de la chute, écran de résultats, Revanche).
- M5 étape 3 : lobby (équipes, format, prêt, lancement), revanche mélangée, retour au lobby.
- M5 étape 4 : Entraînement (sans chrono ni adversaire, boutique gratuite, buste qui se relève).
- M5 étape 5 : revue de code du M5 (7 corrections), liste d'essais « fin du M5 ».
- M5 validé par l'utilisateur ; M6 lancé, plan en 7 étapes validé.
- M6 étape 1 : réglages (souris, champ de vision, confort, qualité, écran, volume, langue), touches remappables,
  menu pause, boutons Réglages et Quitter du menu principal.
- M6 étape 2 : astuces (menu, lobby, préparation) tirées de la configuration.
- M6 étape 3 : marqueurs Steam (6 moments, mode de jeu, une phase par partie).
- M6 étape 4a : sons des packs Kenney (27 sons, variantes au hasard).
- M6 étape 4b : rendu cel-shading, contours, ciel et brouillard selon la phase.
- M6 étape 4c : Bustus complet (visage, voix, casse) et légionnaires ; porte d'équipe corrigée pour les joueurs distants.
- M6 étape 4d : décor des bases et du centre, falaises qui s'effritent en mort subite ; casse du buste appuyé corrigée.
- M6 étape 4e : volumes séparés (effets, musique, voix de Bustus) et musique en couches ; étape 4 terminée.
- M6 étape 5 : accessibilité. M6 étape 6 : performance.
- M6 étape 7 : revue de code du M6 (10 corrections), menu et icône, build de sortie, textes de la page Steam. M6 à valider.
- Rendu refait dans l'esprit de Moon Sweepers (lumière douce, matières, herbe, vent) ; interface à suivre.
- Nouvelle interface (police, icônes, boutique en cartes, visages sur les jauges) ; clics du lobby et de la boutique réparés.
- Décor vivant (oiseaux, montgolfière, torches, orage, Bustus qui bâille) ; le menu ne reste plus dans l'orage.
- Mains en première personne, objets détaillés en main et au sol, coups plus marqués.
- Retours de l'utilisateur (GDD v1.25) : touches de travers après une chute corrigées (la caméra restait tournée par rapport
  au corps), invitation Steam par une liste d'amis dans le jeu (la surcouche Steam n'existe que si Steam lance le jeu),
  quantités visibles et emplacement réservé à l'or, pose sans trous (`Building/PlacementSolver`, `Pieces.MayJoin`),
  pièces posées détaillées (`Editor/PieceModels`). À essayer à deux comptes Steam : l'invitation elle-même.
  Vérifié : pont dans le vide, coins, trous d'un mètre, colonnes, rampes en étage (par script), client à 100 ms sans erreur,
  builds sans erreur. 6 joueurs, 300 pièces : 160 images/s contre 155 avec l'ancien code mesuré juste avant (PC plus chargé que
  lors des mesures précédentes). Réponse aux dialogues « scène modifiée » de l'éditeur : ouvrir une scène vide avant de changer de version.
- Premier essai à deux PC par Steam (retours de l'utilisateur) : chez le joueur qui rejoint, touches de travers, vibrations et
  impression de traverser le sol. Deux causes : les touches partaient avec l'ancienne direction du corps (remise en arrière par
  chaque correction de l'hôte) au lieu de celle de la vue ; les marches étaient recomptées à chaque rejeu, la caméra bougeait de
  près d'un mètre. Corrigé (`PlayerLook.Yaw`, `PredictedMotor`, `PlayerMotor.MoveBody`) ; la vue se tourne aussi vers la bonne
  base après un changement d'équipe. Mesuré sur un client à 200 ms et 5 % de pertes, même trajet : 10 chutes et des recalages
  de 1,5 m avant, aucune chute après ; caméra à 100 ms : 0,98 m de secousse avant, 0,22 m après. À réessayer à deux PC.
- Deuxième essai à deux PC : objets et joueurs qui se téléportent chez celui qui rejoint. Objets : la physique locale du client
  (interpolation) se battait avec la position reçue, même sans latence ; coupée par `Net.FollowHost`. Réserve contre une connexion
  irrégulière : `network.playerBufferTicks` 5, `itemBufferTicks` 6. Réapparition montrée d'un coup (`playerSnapM`) au lieu
  d'une glissade à travers la carte. Mesuré par un relais UDP irrégulier dans les deux sens (le simulateur de FishNet côté client
  n'agit que sur l'envoi), environ 110 ms et 2 % de pertes : objets, sauts 1865 → 2, reculs 4922 → 2.
- Demandes de l'utilisateur (GDD v1.26) : pioche à 9, or dans les bases pendant la préparation, ramassage en marchant. Vérifié par
  script avec un client à 150 ms. À réessayer à deux PC ; l'or en préparation change le début de partie, à surveiller.
- Troisième essai à deux PC (GDD v1.27) : combat qui « lague » chez celui qui rejoint. Cause principale : pour les autres joueurs,
  FishNet rejoue aussi des pas à venir, sans touches reçues (un aller-retour entier) : un joueur frappé était montré directement à la fin de son vol.
  Ces pas sont ignorés (`PredictedMotor.Replicate`). De plus : le coup est jugé sur ce que voit l'attaquant, l'hôte vérifie que le
  corps y était dans les 0,6 s (`MeleeAttack.AuthorityMeleeSeen`, `BodySweep`) ; impact montré tout de suite ; la caméra d'un
  joueur frappé glisse au lieu de sauter (`CameraFeel`, `correctionSmoothing`) ; lissage adaptatif des autres joueurs coupé.
  Mesuré par le relais (environ 140 ms, 2 % de pertes) : projections vues par l'attaquant 0 sur 26 avant la correction des rejeux, 35 sur 36 après ;
  plus grand saut de caméra à la réception d'un coup 4,09 m → 0,38 m.
- Base orange sans planches (reste du décor de test) : même tas que la base bleue, en miroir. Murs : 4 étages posés depuis le sol
  sans bouger (par script). À réessayer à deux PC : combat, et début de partie avec plus d'or.
- Flèches et objets lancés par celui qui rejoint : avant, ils partaient avec un aller-retour de retard et l'hôte les jugeait sur
  les corps actuels, pas sur ceux que voyait le tireur. Maintenant : projectile visible tout de suite chez le tireur
  (`FlightGhost`), l'hôte juge le vol sur les corps tels que le tireur les voyait (`SeenFlight`, `network.projectileRewindSec`
  0,4 s) ; une flèche plantée dans un joueur ne gêne plus son recul. Mesuré par le relais (environ 140 ms, 2 % de pertes), tireur
  à 8 m d'un hôte qui fait des allers-retours : flèches, tirs vus comme touchés mais refusés par l'hôte 16 sur 22 avant, 0 sur 13
  après ; briques : touches vues et coups de l'hôte d'accord, à part les rebonds sur les colonnes du décor. Corps à corps
  et fluidité des autres joueurs inchangés (35 sur 36, pointe 6,6 m/s). Boule de bowling et bombe non compensées.
  Outil de test : `-bwautogive bow+arrow+crate` (builds de développement). À réessayer à deux PC.
- Flèche de direction sur l'aperçu du ventilateur, du sol glissant et du trampoline (GDD v1.28, `Building/PreviewArrow`) ; largeur,
  longueur et opacité réglables dans l'inspecteur (`PlayerBuilder`). Vérifié par captures en entraînement : les 4 sens du ventilateur,
  les deux autres pièces, pose permise et pose refusée. Pas encore essayé à la main.
- Quatrième essai à deux PC (GDD v1.29) : combat à fluidifier et restes de téléportations chez celui qui rejoint. Cause trouvée :
  deux joueurs au contact se bloquaient, mais chaque machine voit l'autre corps à un endroit un peu différent. Mesuré par le relais
  (environ 110 ms, 2 % de pertes), celui qui rejoint poursuit l'hôte 25 s : 888 recalages (83 m cumulés) avant, 4 (1 m) après.
  Les joueurs, l'or et les armes au sol ne bloquent plus les joueurs (`Player/PhysicsLayers`). Vue d'un joueur frappé adoucie
  (`correctionSmoothing` 12 → 8) : plus grand pas de caméra 0,43 m → 0,29 m. Le corps frappé se déplace encore d'un coup chez
  celui qui rejoint (la caméra glisse) : le coup n'est connu qu'après un aller-retour. Équilibrage à confirmer à deux PC.
