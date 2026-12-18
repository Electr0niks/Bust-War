# Brainstorming Bust Wars

Règle : une idée rejetée ne doit pas être reproposée. Une idée validée doit être reportée dans `docs/GDD.md`.

## Idées à valider

### Catalogue d'idées (GDD section 16, après le lancement, après tests)

**Offensifs**
- Grappin (12 or)
- Bombe collante
- Boomerang
- Catapulte portable (peut lancer un coéquipier)
- Souffleur
- Ballon gonflable (8 or)
- Mousse expansive (plateforme temporaire 20 s, n'importe où)
- Lance-filet
- Gant de gravité
- Bélier à deux (+10° sur le buste ; retiré du lancement en GDD v1.1)

**Défensifs**
- Bouclier portable (parade qui renvoie les projectiles)
- Mur gonflable
- Buste leurre
- Cage du buste
- Fil piège
- Pendule
- Flaque de colle
- Capteur d'alarme
- Téléporteur de retour

**Mécaniques**
- Objets qui se combinent grâce à la physique commune (bombe + ballon = bombe volante)
- Lancer son coéquipier
- Saut à la bombe
- Parade
- Points faibles du buste
- Sabotage du générateur adverse
- Ponts éclairs en mousse (plus rapides qu'un pont construit pièce par pièce)
- Événements de carte : vent latéral, gravité basse 30 s, pluie d'objets rares

### Objets rares non retenus pour le lancement (14/12/2026)

Demande : d'autres objets rares que la bombe, inventés pour Bust Wars. Ils apparaissent seulement au centre.
Ce sont des armes : ils ne s'empilent pas.

- **Enclume** : se lance en cloche, à courte portée. 40 dégâts et ragdoll sur un joueur, +8° sur le buste
  si elle tombe dessus par le haut, et elle passe à travers les planches et plateformes. Porteur ralenti.
- **Fusée à chevaucher** : on l'allume et elle emporte le joueur 3 s en ligne droite (orientée à la souris).
  Elle percute et projette tout ce qu'elle touche, +5° sur un buste. Risque de finir dans le vide.
- **Cadeau piégé** : se pose et ressemble à une pile d'or. L'adversaire qui le ramasse déclenche une petite
  explosion (30 dégâts, forte projection, aucun effet sur le buste).
- **Bulle de gravité** : posée, crée une zone de 8 m en gravité basse pendant 15 s. Sauts géants pour
  passer les murs en pierre ou atteindre un buste emmuré.

Retenus pour le lancement : voir « Idées validées » (GDD v1.3).

### Questions encore ouvertes (GDD section 17)

- Progression par expérience débloquant les skins (retirée du jalon M5 en GDD v1.1)

### Direction artistique v2 : « le petit empire de Bustus » (maquette `docs/art/empire_*.png`)

- Chaque base est le petit empire d'un empereur vaniteux : forum pavé en ruine, colonnade autour du buste
  (à moitié écroulée), mosaïque d'équipe sous le socle, bannières.
- Générateur d'or = fontaine où un petit Bustus crache des pièces ; réapparition = petit temple rond à
  coupole ; boutique = étal de marché à auvent rayé avec amphores ; porte d'entrée du pont surmontée de
  deux têtes de Bustus ; tremplin = main de pierre géante de l'empereur.
- Même plan de jeu des deux côtés, décor différent : marbre blanc et lapis (bleu), grès et terre cuite (orange).
- Centre = ancien forum en ruine (colonnes cassées, mosaïque violette). Ponts en planches inchangés.
- Rendu cel-shading avec contours (style B).
- v1.19, voulu par l'utilisateur (« naturel, simple, fluide, pas lourd ») : réglage « Vivant » du terrain d'essai : accélérations souples, légère inertie, caméra et arme vivantes, sons de pas, caméra qui glisse sur les marches.
- v1.18, validé par l'utilisateur : s'accroupir sans tomber du bord, coup à la tête ×1,5, élan (sprint et chute poussent plus fort), aucun avantage à viser en sautant.
- v1.17, demandé par l'utilisateur : tout doit être skill et fluide (comme Minecraft ou Counter-Strike) ; personnages améliorés en petits légionnaires (casque à plumet aux couleurs de l'équipe).
- v1.16, choisi par l'utilisateur : orientation automatique, accroche intelligente (cale automatique contre le socle), aperçu vert ou rouge avec la raison, achat une fois puis construction partout.
- v1.15, choisi par l'utilisateur : Bustus jumeaux et statue du père en morceaux au centre ; ciel qui suit les phases.

### Direction artistique : pistes restantes (proposées le 14/12/2026)

- La base a peur avec son Bustus : statues qui transpirent, fontaine qui tousse, bannières qui tremblent selon l'inclinaison.
- Têtes de statues décapitables par l'adversaire (cosmétique, à clipper).
- Vie du décor : cascade de la fontaine par-dessus le bord, racines sous les îles (les oiseaux posés sont faits).
- Constructions dans le thème : mur en blocs de marbre, dalle de forum, cloche de verre en vitrine de musée.

### Déplacements

- Glissade : C (Ctrl dans le jeu) pendant un sprint, environ 6 m en gardant l'élan ; on peut sauter pendant la glissade. À essayer dans le terrain d'essai (`tools/movement_lab/`).
- Sprint automatique en option (on sprinte vers l'avant sans tenir Maj, Maj fait marcher).

### Construction

- Pose en ligne : maintenir le clic et glisser pour poser une rangée de planches ou de plateformes. L'utilisateur n'est pas sûr : à essayer lors des tests de jeu (M3), si poser pièce par pièce s'avère pénible.

## Idées validées

### Inventaire et construction (demandés par l'utilisateur le 16/12/2026, GDD v1.25)

- Quantité visible sur chaque pile, emplacement en plus réservé à l'or.
- Construction sans trous, et pièces posées plus belles.
- Invitation des amis Steam depuis le jeu.
- PvP plus fluide, or plus rapide et pièces classiques moins chères (retours d'un ami, 18/12/2026, GDD v1.29).
- Flèche de direction sur l'aperçu des pièces orientées : ventilateur, sol glissant, trampoline (18/12/2026, GDD v1.28).

### Décor vivant (toute la liste validée par l'utilisateur le 16/12/2026, GDD v1.23)

Purement visuel et sonore : jamais confondable avec un joueur ou un projectile, sans effet sur le jeu, coupé ou adouci par
« Réduire les flashs et clignotements » pour ce qui clignote.

- **Ciel** : vols d'oiseaux en V, nuages qui dérivent, montgolfière à l'effigie de Bustus au loin, feuilles et pétales au vent.
- **Îles** : oiseaux posés sur les colonnes qui s'envolent quand on approche, papillons sur les fleurs, eau des fontaines
  animée, petits cailloux qui tombent sous les bords.
- **Coucher de soleil** : lucioles, torches qui s'allument, oiseaux qui rentrent.
- **Orage** : éclairs dessinés au loin avec tonnerre en retard, pluie, bannières et herbe secouées par le vent.
- **Joueurs et Bustus** : poussière sous les pas et à l'atterrissage, Bustus qui cligne des yeux, bâille et suit un oiseau
  du regard.

Toutes reportées dans le GDD v1.1 (14/12/2026).

**Choisies par l'utilisateur**
- Tout s'empile dans l'inventaire, sauf les armes (batte, maillet, arc, bombe).
- On peut construire autour du buste adverse, y compris pour l'emmurer.

**Recommandations de Claude, acceptées en bloc par l'utilisateur (à revoir si besoin)**
- Inclinaison du buste en vecteur (toutes directions) ; victoire dès 35° atteints.
- Pousser le buste ne fait que le redresser (−3°/s, n'importe quelle équipe) ; main nue sans effet.
- Cale de planches : ×0,5 sur l'inclinaison dans sa direction, non cumulable.
- Filet de sécurité : consommé à 35°, l'inclinaison revient à 20°.
- Montée en tension à 15 min, mort subite à 25 min ; l'effritement supprime le socle renforcé et le redressement automatique.
- 4 planches de départ par joueur (au lieu de 8 par équipe).
- Flèches empilées dans leur propre emplacement, vendues par 5 (5 or).
- Plateforme 3 or, rampe 4 or ; limite de pile à 99.
- Générateur de base amélioré : 1 pièce toutes les 2 s ; pièces au premier qui les ramasse.
- Bélier à deux, skins et progression sortis du lancement ; bac à sable gardé en M5 comme outil de test.

**GDD v1.2**
- Choisi par l'utilisateur : tout se détruit, mais tout se contourne aussi (construire par-dessus, sauter,
  grimper) ; un outil de démolition rapide (la pioche) ; valeurs de résistance choisies par logique, à régler en test.
- Recommandations de Claude appliquées : tir allié qui pousse sans blesser ; 2 s d'invulnérabilité à la
  réapparition ; générateur de base proportionnel à la taille de l'équipe ; cloche de verre qui bloque
  toute inclinaison tant qu'elle tient.

**GDD v1.3**
- Objets rares du lancement, validés par l'utilisateur : bombe, boule de bowling géante, aimant géant,
  boule d'échange, tirés au hasard à chaque apparition.
- Identité du buste, laissée au choix de Claude : **Bustus**, buste d'empereur antique imbu de lui-même,
  aux couleurs de l'équipe, dont l'expression suit l'inclinaison (hautain, inquiet, paniqué, terrifié,
  cri pendant la chute). Les deux Bustus face à face servent de visuel Steam.

**GDD v1.4 (choix laissés à Claude)**
- Clips : marqueurs dans l'enregistrement de jeu Steam et titres de fin de partie (« Coup de grâce »,
  « Agent de voyage », « Kiné de Bustus »…). Pas de replay maison en dehors du ralenti sur la chute.
- Titre « Bust Wars » gardé : libre sur Steam, malgré deux jeux voisins (Bust Buddies, Clash of Busts).

**GDD v1.5 (choix laissés à Claude)**
- Bouton Revanche en fin de partie, avec option « équipes mélangées ».
- Bac à sable accessible aux joueurs (« Entraînement ») avec un Bustus qui se relève ; astuces de chargement
  au lieu d'un tutoriel.

**GDD v1.6 (équilibrage validé par l'utilisateur)**
- Socle renforcé à 20 or ; générateur central à ×1,5 ; objets rares toutes les 90 s (60 s en tension).

**GDD v1.7**
- Demandé par l'utilisateur : déplacements très fluides, rien de lourd. Traduit en règles : accélération
  quasi immédiate, 70 % de contrôle en l'air, saut tolérant, pas d'endurance, marche 6 m/s, sprint 9 m/s.
- Tremplin par base vers le centre (gardé en v1.9).

**GDD v1.9**
- Voulu par l'utilisateur : moins de routes. Une seule route fixe (base, pont, centre, pont, base) ; les
  contournements se construisent ; pas de construction hors de sa base pendant la préparation.

**GDD v1.20**
- Demandé par l'utilisateur : critères de rendu dans l'esprit de Moon Sweepers (low poly chanfreiné propre, lumière
  franche, ombres froides, brouillard sous les îles, bloom léger sur les émissifs, AO subtile, lisibilité d'abord).

**GDD v1.21**
- Validé par l'utilisateur au M4 : les défenses à effet poussent dans le sens où regardait le poseur ; sol glissant
  4 m/s (30 % de contrôle), trampoline 10 m à 55°, ventilateur 4 m/s jusqu'à 6 m ; cloche et filet accrochés au buste
  de son équipe à moins de 8 m ; un filet détruit par une bombe ne sauve pas le buste dans la même explosion.

## Idées rejetées (ne pas reproposer)

- Annuler une pose dans les 3 s avec remboursement : une pièce posée est définitive
- Thème chantier
- Thème jouets
- Styles de base à choisir dans un menu
- Compteur de projection façon Smash Bros (remplacé par PV + projection)
- Aide à l'équipe en difficulté
- Partie en plusieurs manches
- Armes à feu automatiques
- Garder ses armes après une chute
- Construction limitée à sa base
- Moteur Unreal
- Noms déjà pris : Wobble Wars, Topple, Knockoff, Plinth, Bust Buddies, Clash of Busts, tout nom contenant « Bed »
- Tutoriel guidé et défis courts (remplacés par l'Entraînement libre et les astuces)
- Plusieurs chemins fixes entre les bases (passage nord, plateformes sud) : trop de routes
- Caméra du tueur et replay des dernières secondes au lancement (remplacés par les marqueurs Steam)
