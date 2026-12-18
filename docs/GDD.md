# Bust Wars : document de conception pour l'agent de développement

Version 1.29 du 18/12/2026 (historique en section 18). Ce document est la source de vérité du projet. En cas de doute, suivre ce document ; si une information manque, poser la question au lieu d'inventer.

## 0. Règles de travail pour l'agent

- Avancer **jalon par jalon** (section 13). Ne pas commencer un jalon tant que les critères du précédent ne sont pas validés par un humain.
- **Ne rien implémenter de la section 14 (hors périmètre)** sans demande explicite.
- Toutes les valeurs numériques d'équilibrage (dégâts, prix, durées, angles…) vont dans **un seul fichier de configuration** (ScriptableObject ou JSON), jamais en dur dans le code. Les valeurs de la section 15 sont les valeurs de départ.
- Garder le code simple et lisible : une responsabilité par script, noms explicites en anglais, commentaires courts en anglais.
- Le jeu est multijoueur dès la conception : toute logique de gameplay doit pouvoir tourner côté hôte (autorité serveur), même pendant les jalons solo.
- Commits Git fréquents, un commit par fonctionnalité qui marche.
- Les sensations de jeu se règlent à la main par un humain : exposer les paramètres dans l'inspecteur ou le fichier de config pour qu'ils soient faciles à ajuster.
- **Qualité avant quantité** : petit jeu, mais pas bâclé. Une fonctionnalité n'est terminée que si elle respecte la définition de « terminé » de `docs/QUALITY.md` (testée en jeu, retour visuel et sonore, aucune erreur, performances tenues, cas limites essayés). La finition se fait à chaque jalon, pas seulement au M6.

## 1. Résumé du jeu

Bust Wars est un party game multijoueur compétitif en **première personne**, en équipes (**2v2 en mode standard**, 1v1 et 3v3 possibles). Chaque équipe a une base sur une île flottante, avec un **buste géant posé sur un socle au bord du vide**. Le but : **faire tomber le buste adverse** tout en protégeant le sien. Les joueurs récoltent de l'or, achètent armes, objets et défenses, construisent librement partout sur la carte et se projettent dans le vide.

- Piliers : chaos physique et vraie visée (pas d'arme à feu automatique) ; un peu de stratégie (or, boutique, centre à contrôler) ; un seul rôle pour tout le monde ; parties entre amis ; moments drôles faciles à clipper.
- Durée : une seule manche continue, environ **30 minutes** si la partie est serrée, moins si elle est déséquilibrée.
- Plateforme : PC, Steam. Prix visé : environ 5 €.
- Inspirations : Bed Wars (protéger sa base, détruire celle des autres), R.E.P.O. (objets physiques en première personne), How to Fish (barre d'inventaire simple), Meccha Chameleon (concept simple, multi entre amis).

## 2. Décisions fixées

| Sujet | Décision |
| --- | --- |
| Moteur | Unity 6, C# (voir section 12) |
| Vue | Première personne |
| Formats | 2v2 standard ; 1v1 et 3v3 sur la même carte |
| Carte | Une seule arène symétrique, taille fixe, équilibrée pour le 2v2 |
| Rôles | Un seul rôle, mêmes capacités pour tous |
| Inventaire | Barre de 5 emplacements, plus un réservé à l'or ; **tout s'empile sauf les armes** |
| Vie | 100 PV, régénération après 5 s sans dégâts |
| Combat | Les coups retirent de la vie **et** projettent la cible (projection fixe par arme) |
| Mort | Par PV à zéro (inventaire au sol, ramassable) ou chute dans le vide (inventaire perdu) |
| Victoire | L'inclinaison du buste adverse atteint 35° (sauf si un filet de sécurité le rattrape) : il bascule et la victoire est déclarée |
| Construction | Libre, à tout moment, partout sur la carte, **y compris autour du buste adverse** (3 garde-fous, section 9) |
| Défenses | **Tout se détruit**, et tout se contourne aussi (construire par-dessus, sauter, grimper) |
| Tir allié | Les coups poussent les coéquipiers mais ne leur retirent pas de PV |
| Joueur qui quitte | Rien : la partie continue, aucune compensation |
| Hôte qui quitte | La partie s'arrête ; tout le monde revient au menu avec un message clair (pas de migration d'hôte) |
| Équipe en difficulté | Aucune aide (pas de bonus d'or ni de rattrapage) : jeu purement compétitif |
| Thème | Aucun thème narratif : arène stylisée low poly, bleu contre orange |
| Parties au lancement | Entre amis uniquement (lobbies privés Steam) |
| Langues | **Français et anglais** au lancement. Langue par défaut : celle de Steam si c'est l'une des deux, sinon l'anglais ; modifiable dans les réglages. Aucun texte en dur dans le code : tout passe par `unity/Assets/_Project/Localization/` |
| Titre | **Bust Wars**, gardé. Aucun jeu de ce nom sur Steam au 14/12/2026. Jeux voisins à ne pas imiter : Bust Buddies (sculpture de bustes en marbre), Clash of Busts. Revérifier avant de créer la page Steam. |

## 3. Déroulement d'une partie

1. **Préparation (2 min)** : chaque équipe pose ses premières défenses avec un stock de départ (4 planches et 20 or par joueur). Une barrière au centre empêche de traverser.
2. **Milieu de partie** : les générateurs produisent de l'or, les objets rares apparaissent au centre, les bases se renforcent. On attaque, on défend, on reconstruit.
3. **Montée en tension (à 15 min)** : générateurs ×1,5, objets rares plus fréquents.
4. **Mort subite (à 25 min)** : les socles s'effritent, c'est-à-dire que le socle renforcé perd son effet, que les bustes ne se redressent plus seuls, et que l'inclinaison infligée compte double, jusqu'à ce qu'un buste tombe.

Fin de partie : replay au ralenti de la chute du buste (3 s), puis écran de résultats avec les titres de fin de partie (section 11.2).

Après les résultats, l'hôte choisit entre :
- **Revanche** : nouvelle partie tout de suite, même lobby, mêmes équipes ;
- **Revanche, équipes mélangées** : même lobby, équipes tirées au hasard ;
- **Retour au lobby**.

Les autres joueurs voient le choix de l'hôte et peuvent quitter à tout moment.

## 4. Joueur

### Commandes (clavier AZERTY par défaut, remappables)

| Touche | Action |
| --- | --- |
| ZQSD | Se déplacer |
| Espace | Sauter |
| Maj | Sprinter |
| Ctrl (maintenu) | S'accroupir |
| E | Ramasser l'objet visé (sur une pile du même objet, sinon premier emplacement libre) |
| 1 à 5 / molette | Choisir l'emplacement actif |
| Clic gauche | Utiliser, frapper ou lancer l'objet en main |
| Clic droit (maintenu) | Charger un lancer ou un tir plus fort |
| G | Lâcher l'objet en main devant soi (un seul exemplaire de la pile) |
| R | Pivoter une pièce en mode construction |
| Clic gauche, main vide | Pousser / frapper (8 dégâts, faible projection) |

### Principe : un jeu de skill, fluide et lisible

Comme dans Counter-Strike ou le PvP de Minecraft, c'est le joueur qui fait la différence, jamais le hasard ni une animation pataude :
- **Aucun hasard dans le combat** : pas de dispersion aléatoire, pas de coup critique aléatoire, pas de dégâts variables. Un même geste donne toujours le même résultat. (Le seul hasard du jeu reste le choix de l'objet rare qui apparaît au centre.)
- **Ce qu'on voit est ce qu'on touche** : la zone de touche d'un joueur est une capsule pour le corps et une sphère pour la tête, collées à sa silhouette, identiques pour tous. Le plumet, la cape et les futurs éléments cosmétiques ne changent jamais la zone de touche.
- **Coups lisibles** : chaque coup a une préparation visible et courte (le maillet est levé au-dessus de l'épaule avant de frapper). On peut lire l'attaque adverse et l'esquiver ; aucune animation ne bloque le déplacement ou la visée.
- **Quatre mécaniques de skill** (valeurs dans `balance.json`, sections `combat` et `movement`) :
  - **S'accroupir** : marche lente (2,5 m/s), zone de touche abaissée (70 % de la hauteur), et **on ne tombe pas du bord** en marchant accroupi. On peut ainsi construire au bord du vide et poser une planche sous ses pieds pour avancer au-dessus du vide. Sauter reste possible (et peut faire tomber).
  - **Coup à la tête** : ×1,5 dégâts sur la sphère de la tête, pour les coups au corps à corps et les flèches. La projection ne change pas. Exemples : batte 22,5 au lieu de 15, flèche chargée 52,5 au lieu de 35 (jamais mortelle d'un seul coup).
  - **Élan** : la projection d'un coup au corps à corps augmente avec la vitesse du frappeur : rien en marchant, jusqu'à +30 % en sprintant (9 m/s). La vitesse de chute compte aussi (pas la montée) : frapper en retombant d'un saut pousse plus fort. Exemple : maillet en sprint, 10,4 m au lieu de 8.
  - **Se battre en étant touché** (v1.29) : un joueur projeté par un coup garde une partie de son contrôle en l'air (`knockbackControl` 0,5) : aller contre le coup le raccourcit sans l'annuler. Il peut riposter pendant le vol et atterrit en courant, sans arrêt net. Tremplins et trampolines, eux, n'en laissent aucun.
  - **Clic anticipé** (v1.29) : un clic jusqu'à 0,2 s avant que l'arme soit prête est gardé (`attackBufferSec`) ; maintenir le bouton ne frappe pas en continu.
  - **Les joueurs ne se bloquent pas entre eux** (v1.29) : on peut se traverser, comme l'or et les armes au sol. Les coups, les caisses, les murs et les portes ne changent pas. Sans cela, chaque contact provoquait des recalages chez celui qui rejoint (`docs/TECH.md`).
  - **Pas d'avantage à sauter pour viser** : aucune dispersion, ni au sol ni en l'air, et l'arc ne se charge pas plus vite en l'air.
- **Ressenti réseau honnête** : les déplacements sont prédits côté client (section 12) et l'hôte valide les coups en tenant compte de la latence (compensation de latence) : un coup qui touchait sur l'écran du tireur compte. Détails : `docs/TECH.md`.

### Sensations de déplacement

Priorité : des déplacements **très fluides et légers**, jamais lourds. Le chaos vient des coups et des objets, pas d'un personnage pataud.

- **Naturel, souple, jamais lourd** (réglage « Vivant » choisi dans le terrain d'essai) : départ vif qui s'adoucit en arrivant à pleine vitesse (80 % de la vitesse en 0,1 s, 98 % en 0,2 s) et arrêt amorti en 0,14 s. Une légère inertie qui rend le mouvement naturel, jamais une inertie qui empêche de tourner ou de s'arrêter.
- **Élan conservé** : on garde sa vitesse en sautant et en atterrissant ; changer de direction au sol est immédiat.
- **Contrôle en l'air** : on garde environ 75 % du contrôle au sol pendant un saut, pour corriger sa trajectoire.
- **Saut tolérant** : on peut encore sauter 0,12 s après avoir quitté un bord, et un appui sur Espace jusqu'à 0,12 s avant l'atterrissage est pris en compte.
- **Sprint libre** : pas d'endurance, pas de délai.
- **Rien ne ralentit**, sauf la boule de bowling (pas de sprint en la portant).
- **Caméra et arme vivantes, mais discrètes** : léger balancement en marchant, petite inclinaison en pas de côté (1,2°), champ de vision un peu élargi au sprint, léger tassement aux atterrissages durs ; l'arme suit les pas et traîne un peu derrière la souris. La caméra glisse sur les marches au lieu de sauter. Chaque effet de caméra se baisse ou se coupe dans les réglages (confort).
- **Sons de déplacement** : pas différents selon le sol (bois, pierre, herbe), saut, atterrissage plus ou moins lourd. Ils comptent autant que la physique dans la sensation de fluidité.
- **Souris brute** : aucune accélération ni lissage de la souris ; la caméra suit la main exactement.
- Marches de 0,5 m montées sans sauter, glissade sur les arêtes plutôt que blocage.
- **Sauts nets, jamais flottants** : gravité plus forte que la réalité (22 m/s²) et chute 1,25 fois plus rapide que la montée.
- Toutes ces valeurs sont dans `balance.json` (`movement`) pour être réglées à la main au M1. Elles se testent dès maintenant dans le **terrain d'essai** jouable dans un navigateur (`tools/movement_lab/index.html`) : parcours, mannequins à frapper, préréglages à comparer (Actuel, Nerveux, Aérien, Doux) et curseurs. Ce terrain applique exactement ces règles ; le choix fait dedans est reporté dans `balance.json`.

### Règles

- Inventaire : 5 emplacements. **Les armes** (batte, maillet, pioche, arc, bombe) prennent un emplacement chacune et ne s'empilent pas. **Tout le reste s'empile** par type dans un seul emplacement (or, flèches, briques, caisses, planches, ventilateurs, défenses), jusqu'à 99 par pile. Un sixième emplacement ne prend que **l'or** : il se remplit en premier, et seul l'or au-delà de 99 occupe les autres emplacements (dépensé en premier). La quantité de chaque pile est écrite sur son emplacement. L'objet sélectionné est visible en main.
- Ramasser ou acheter un objet le range d'abord sur la pile du même type, sinon dans le premier emplacement libre. Si aucun n'est possible, le ramassage échoue et l'achat est grisé.
- Un objet rangé n'est qu'une donnée (identifiant + quantité). Il ne redevient un objet physique qu'une fois lâché, lancé ou posé.
- Vie : 100 PV. Après 5 s sans dégâts, +5 PV par seconde.
- Ragdoll : un coup fort ou un objet lancé fort envoie la cible en ragdoll 1,5 s. La caméra suit le corps, avec une option dans les réglages pour réduire l'effet.
- Mort par les coups : tout l'inventaire (armes, objets, or) tombe au sol à l'endroit de la mort, ramassable par n'importe qui. Une pile tombe en un seul objet ramassable qui garde sa quantité.
- Chute dans le vide : tout l'inventaire est perdu.
- Réapparition dans sa base après 5 s, à main nue, PV au maximum, avec **2 s d'invulnérabilité** qui s'arrêtent dès que le joueur frappe, lance ou pose quelque chose.
- **Tir allié** : un coup, un projectile ou une explosion projette normalement un coéquipier, mais ne lui retire aucun PV.
- Alerte à l'écran quand un adversaire touche le socle de son propre buste.

## 5. Le buste et son inclinaison

- Le buste n'a pas de PV. Son inclinaison est un **vecteur horizontal** : sa longueur est l'angle (en degrés), sa direction est le côté vers lequel il penche. Il peut donc pencher dans toutes les directions, y compris vers sa propre île.
- Chaque coup ajoute au vecteur une inclinaison dans la direction du coup (projetée à l'horizontale). Un coup venant du côté opposé à la pente la réduit.
- Le buste bascule quand l'angle **atteint 35°**.
- Après 20 s sans être touché, il se redresse de 1° par seconde.
- **Pousser** (main vide, clic gauche maintenu au contact) ne peut que **réduire** l'inclinaison, de 3° par seconde, quelle que soit l'équipe. Pousser ne fait jamais pencher le buste.
- **Coups à main nue** : aucun effet sur le buste. Seuls les coups lourds et les objets lancés le font bouger.
- **Caler avec des planches** : une planche posée au contact du socle, du côté où le buste penche, divise par deux l'inclinaison ajoutée dans cette direction (non cumulable). La cale se casse comme une planche normale (maillet, bombe).
- **Filet de sécurité** : si le buste atteint 35° alors que son équipe a un filet intact, le filet est consommé et l'inclinaison revient à 20°, dans la même direction. Il n'y a pas de victoire.
- Une jauge d'inclinaison des deux bustes est toujours visible à l'écran.
- **Construction autour du buste** : autorisée pour les deux équipes, y compris pour emmurer le buste adverse (voir section 9).
- **Implémentation** : l'inclinaison est une valeur calculée par l'hôte et appliquée à la rotation du buste (pas de simulation physique complète). Quand l'angle atteint 35° sans filet, la victoire est déclarée ; le buste devient alors un rigidbody physique pour une chute spectaculaire, purement visuelle.

| Action sur le buste | Inclinaison ajoutée |
| --- | --- |
| Coup de maillet en haut du buste | +6° |
| Coup de maillet à la base | +3,5° |
| Bombe à moins de 2 m | +12°, dans le sens opposé à la bombe |
| Boule de bowling qui percute le buste | +6° |
| Caisse ou brique lancée | +2° |
| Coup de batte | +1,5° |
| Coup à main nue ou de pioche, flèche | 0° |
| Joueur qui pousse (n'importe quelle équipe) | −3° par seconde (réduction uniquement) |

Modificateurs, multipliés entre eux : socle renforcé ×0,7 ; cale de planches ×0,5 dans sa direction ; mort subite ×2 (et le socle renforcé ne compte plus). Exactement 6 coups de maillet en haut suffisent pour un buste non défendu.

## 6. Armes

Aucune arme ne tire en automatique. Les projectiles suivent une trajectoire courbe (gravité), sans aide à la visée. Seuls les coups lourds font vraiment bouger le buste.

| Arme | Type | Dégâts | Projection | Cadence | Prix (or) |
| --- | --- | --- | --- | --- | --- |
| Main nue | Corps à corps | 8 | Faible (1,5 m) | 1 coup / 0,4 s | Gratuit |
| Pioche | Corps à corps (outil) | 15 | Faible (2 m) | 1 coup / 0,8 s | 12 |
| Batte | Corps à corps | 15 | Moyenne (4 m) | 1 coup / 0,45 s | 10 |
| Maillet géant | Corps à corps | 30 | Forte (8 m) | 1 coup / 1,2 s | 25 |
| Arc | Distance | 15 à 35 selon la charge | Faible (2 m) | Charge complète en 1 s | 15 (flèches à part) |
| Brique (lancée) | Distance | 10 | Moyenne | Selon l'objet | 3 les 3 |
| Caisse (lancée) | Distance | 15 | Moyenne | Selon l'objet | 2 |
| Bombe à retardement | Distance / posée | 50 en zone (rayon 4 m) | Très forte | Explose après 3 s | Rare, centre uniquement |

- Les **armes** (batte, maillet, pioche, arc, bombe) occupent chacune un emplacement et ne s'empilent pas.
- **Pioche** : l'outil de démolition. Faible contre les joueurs, aucun effet sur le buste, mais elle casse les constructions presque 2 fois plus vite que le maillet (section 9).
- Briques et caisses sont des **objets** : elles s'empilent.
- **Flèches** : elles s'empilent dans leur propre emplacement (1 or la flèche, vendues par 5). L'arc tire les flèches de cette pile ; sans flèches, il ne tire pas.

## 7. Objets et apparitions

- Objets courants (caisse, brique, planche, flèches, ventilateur) : achetés à la boutique de sa base.
- Objets rares : apparaissent seulement au centre, environ toutes les 90 s (60 s en montée en tension), annoncés à l'écran. Chaque apparition tire au hasard un objet de la liste ci-dessous. Le compte à rebours ne tourne que lorsque le piédestal est vide : les objets ne s'accumulent pas si personne ne vient les prendre. Ce sont des armes : ils ne s'empilent pas et ne s'achètent pas.

| Objet rare | Utilisation | Effet |
| --- | --- | --- |
| Bombe à retardement | Lancée ou posée | Voir section 6 |
| Boule de bowling géante | Clic gauche : on la fait rouler devant soi | 20 dégâts et forte projection (8 m) sur chaque joueur touché, 10 dégâts aux constructions (casse les planches), +6° sur le buste percuté. Pas de sprint en la portant. Elle disparaît en tombant dans le vide ou au bout de 10 s d'arrêt. |
| Aimant géant | Clic gauche : activation, usage unique | Pendant 5 s, attire vers le porteur tous les objets libres à moins de 10 m (pièces d'or, caisses, briques, armes au sol). Sert à voler l'or d'un générateur adverse ou à ramasser l'inventaire d'un mort. N'attire ni les joueurs ni les constructions. |
| Boule d'échange | Lancée (trajectoire courbe) | Le premier joueur touché échange sa place avec le lanceur, adversaire ou coéquipier. Sans joueur touché, elle se perd. Portée maximale de 30 m. |
- Ventilateur : posé, pousse en continu objets et joueurs en face de lui.

## 8. Économie

- **Générateur de base** : 1 pièce d'or physique toutes les 2 s en 2v2, à ramasser dans sa base. Le rythme suit la taille de l'équipe pour que chaque joueur gagne autant quel que soit le format : 1 pièce toutes les 4 s en 1v1, toutes les 1,3 s en 3v3 (intervalle = 4 s ÷ nombre de joueurs de l'équipe). Les pièces appartiennent à celui qui les ramasse (premier arrivé, premier servi), y compris un adversaire.
- **Pendant la préparation**, les générateurs de base produisent déjà (deux fois plus vite, `prepGenFactor`) : environ 60 or par joueur en 2 minutes ; le générateur central attend la fin de la préparation.
- **Générateur de base amélioré** (achat d'équipe) : rythme ×1,5 (1 pièce toutes les 1,3 s en 2v2).
- **Générateur central** : 1,5 fois plus rapide qu'un générateur de base de 2v2 (45 or/min), accessible aux deux équipes, au même rythme dans tous les formats.
- L'or est **personnel**, empilé dans un emplacement de la barre. On peut le lâcher (G) pour le donner à un coéquipier.
- **Boutique** : un comptoir dans chaque base, onglets Armes, Objets, Défenses, Équipe. Un clic achète ; l'objet va sur la pile du même type ou dans le premier emplacement libre. Article trop cher ou inventaire plein : bouton grisé.

| Article (Objets / Équipe) | Prix (or) |
| --- | --- |
| Caisse | 2 |
| 3 briques | 3 |
| 4 planches | 3 |
| 5 flèches | 5 |
| Ventilateur | 15 |
| Générateur de base amélioré (équipe) | 30 |
| Socle renforcé (équipe) | 20 |

## 9. Défenses et construction

Chaque défense a sa contre-mesure : il n'existe pas de base parfaite. Aucun style de base n'est imposé, chaque équipe invente la sienne. **Tout peut être détruit**, mais détruire n'est pas la seule réponse : on peut aussi **contourner** (sauter, construire par-dessus, grimper, passer ailleurs).

| Défense | Rôle | Se contourne | Résistance | Prix (or) |
| --- | --- | --- | --- | --- |
| Planche (vendue par 4) | Barrière basse (1 m), cale le buste | Sauter par-dessus | 10 | 3 les 4 |
| Mur en pierre | Barrière haute (2,5 m) | Rampe ou plateforme par-dessus | 60 | 6 |
| Porte d'équipe | Laisse passer seulement son équipe | Passer par ailleurs | 30 | 8 |
| Sol glissant | Fait glisser les assaillants vers le bord | Sauter par-dessus, poser une plateforme dessus | 10 | 8 |
| Trampoline éjecteur | Renvoie l'assaillant, souvent dans le vide | Contourner, poser une planche dessus | 6 | 15 |
| Cloche de verre | Enferme le buste : tant qu'elle tient, il ne peut pas pencher | Aucun : il faut la casser | 40 | 20 |
| Filet de sécurité | Rattrape le buste une fois (section 5) | Aucun : il faut le couper | 20 | 25 |
| Ventilateur | Pousse objets et joueurs | Passer derrière, le bloquer avec une planche | 15 | 15 |
| Plateforme | Pièce de structure (sols, ponts, tours) | Sauter, passer dessous | 10 | 2 |
| Rampe | Pièce de structure (accès en hauteur) | Sauter, passer dessous | 15 | 2 |

**Dégâts aux constructions** (points de résistance retirés par coup) :

| Source | Dégâts | Exemple |
| --- | --- | --- |
| Main nue | 1 | Une planche en 10 coups |
| Flèche | 2 | Un trampoline en 3 flèches |
| Brique ou caisse lancée | 2 | |
| Batte | 2 | |
| Maillet | 8 | Porte en 4 coups, mur en pierre en 8 coups |
| Pioche | 9 | Mur en pierre en 7 coups, planche en 2 coups ; presque 2 fois plus vite que le maillet |
| Bombe | 60 dans un rayon de 4 m | Casse un mur en pierre ou une cloche d'un coup |

Quand la cloche de verre casse sous une bombe, l'explosion qui l'a cassée ne fait pas pencher le buste.

Règles :

- **Contournement** : l'aperçu de pose s'accroche à n'importe quelle surface, y compris aux constructions adverses. On peut donc poser une rampe contre un mur ennemi, une plateforme sur un sol glissant ou une planche sur un trampoline. Le saut (1,2 m) franchit une planche (1 m) mais pas un mur en pierre (2,5 m). Le joueur monte seul les petites marches (jusqu'à 0,5 m).
- Une pièce détruite libère sa place dans la limite de 150 pièces de l'équipe. Elle n'est pas remboursée.
- On peut aussi casser les pièces de sa propre équipe (pour se frayer un passage ou reconstruire autrement).
- Les défenses et pièces achetées vont dans l'inventaire (empilées par type) et se posent depuis la barre.
- Construction possible à tout moment et **partout sur la carte** : ponts vers la base adverse, tours au centre, rampes pour atteindre le buste ennemi, **murs autour du buste adverse** (tactique voulue : elle se contre au maillet ou à la bombe).
- Trois garde-fous seulement : pas de construction à moins de 3 m d'un point de réapparition ou d'une boutique ; hauteur maximale de 12 m au-dessus des îles ; 150 pièces posées au maximum par équipe (performances réseau).
- Pose : sélectionner la pièce dans la barre (pas de mode construction séparé), aperçu transparent, clic gauche pour poser ; la pose est instantanée. Pour que construire ne soit jamais pénible :
  - **orientation automatique** : la pièce se tourne d'elle-même face au joueur, une rampe se tourne vers le haut de la surface visée ; R ne sert qu'à corriger ;
  - **accroche intelligente** : l'aperçu s'aligne sur la grille et sur les bords et à la hauteur des pièces voisines, **sans trou** : deux pièces peuvent se rentrer un peu l'une dans l'autre là où elles se touchent (coin, mur au bord d'un sol), deux pièces de même type peuvent se recouvrir en partie pour boucher un passage d'un mètre, et le décor ne gêne que s'il atteint le cœur de la pièce. Un mur visé sur le bas d'un mur le prolonge du côté visé ; visé sur le haut d'un mur, ou dans le vide juste au-dessus, il se pose **par-dessus** (`stackAimFraction`), de plus loin que les autres pièces (`stackReachM`) : on monte jusqu'à la hauteur maximale sans quitter le sol. Une plateforme ou une rampe visée vers le vide prolonge le sol sous les pieds, une plateforme visée en haut d'un mur se pose dessus. Les joueurs, les bustes et les générateurs d'or bloquent toujours la pose. Une planche posée contre le socle d'un buste se place d'elle-même en cale ;
  - **aperçu clair** : vert si la pose est possible, rouge sinon, avec la raison sous le viseur (`docs/UI.md`). Le ventilateur, le sol glissant et le trampoline montrent en plus une **flèche de direction** qui tourne avec R (souffle sur toute sa portée, sens de glisse, sens du saut) ; elle disparaît une fois la pièce posée ;
  - **pas d'aller-retour** : les pièces s'empilent dans l'inventaire (jusqu'à 99) ; on achète une fois à la boutique de sa base, puis on construit n'importe où.
- Une pièce posée est définitive : pas d'annulation ni de remboursement (pour la reprendre, il faut la casser).
- **Défenses à effet** (v1.21) : le sol glissant, le trampoline et le ventilateur agissent **dans le sens où regardait celui qui les a posés** (R pour corriger). Porte d'équipe, sol glissant et trampoline n'agissent que sur l'équipe adverse ; le ventilateur souffle sur tout le monde. Valeurs de départ : sol glissant 4 m/s, l'adversaire n'y garde que 30 % de son contrôle ; trampoline : projection de 10 m à 55° ; ventilateur : 4 m/s sur les joueurs jusqu'à 6 m, coupé par toute pièce posée devant lui (section 15, `defenses`).
- **Défenses du buste** (v1.21) : la cloche de verre et le filet de sécurité ne se visent pas, ils s'accrochent d'eux-mêmes au buste de son équipe (la cloche par-dessus, le filet au bord du vide derrière le socle), à condition d'être à moins de 8 m de lui. Un filet détruit par une bombe ne sauve pas le buste dans la même explosion.
- Les défenses sont **statiques** tant qu'elles tiennent ; elles ne deviennent des morceaux physiques qu'en cassant (allège le réseau).
- Les bases ne sont jamais remises à zéro pendant la partie.

## 10. Carte

- Une arène symétrique, taille fixe, équilibrée pour le 2v2. Environ 12 à 15 s de course d'une base à l'autre au sprint.
- **Deux bases** sur des îles face à face : boutique, générateur d'or, point de réapparition, buste sur son socle au fond, au bord du vide.
- **Une île centrale légèrement surélevée** : générateur d'or rapide, apparition des objets rares, meilleur poste de tir pour l'arc.
- **Une seule route fixe** : base, pont, île centrale, pont, base adverse (cotes dans `docs/MAP.md`). Tout le monde passe par le centre, ce qui garantit les rencontres.
- **Les autres chemins se construisent** : pour contourner le centre, il faut poser son propre pont dans le vide. Contourner coûte donc de l'or et du temps, et un pont construit peut être cassé par l'adversaire.
- **Un tremplin par base**, à l'avant : il propulse le joueur en cloche jusqu'à l'île centrale (environ 2 s de vol, sans pouvoir agir). Rapide, mais on arrive visible et exposé aux flèches. Les tremplins font partie de la carte : ils ne se détruisent pas et ne se bloquent pas par construction (zone interdite de 3 m).
- **Du vide tout autour** : poussées et explosions font tomber les joueurs.
- Une barrière au centre pendant la préparation (et interdiction de construire hors de sa base pendant cette phase, pour qu'on ne contourne pas la barrière par un pont).

## 11. Direction artistique

- Thème : **le petit empire de Bustus**. Îles flottantes dans le ciel, low poly **à lumière douce** (v1.22), formes simples, couleurs franches, peu de textures. Maquettes : `docs/art/` (fichiers `empire_*.png`).
- Chaque base est le petit empire vaniteux de son Bustus : forum pavé en ruine (herbe entre les dalles), colonnade autour du buste à moitié écroulée, mosaïque d'équipe sous le socle, bannières, cyprès. Ses statues sont partout :
  - générateur d'or : fontaine où un petit Bustus crache les pièces ;
  - réapparition : petit temple rond à coupole ;
  - boutique : étal de marché à auvent rayé, amphores ;
  - entrée du pont : porte surmontée de deux têtes de Bustus ;
  - tremplin : main de pierre géante de l'empereur qui lance vers le centre.
- Même plan de jeu des deux côtés, décor différent : marbre blanc et lapis pour le bleu, grès et terre cuite pour l'orange. Le décor ne doit jamais gêner la lecture du jeu (buste, joueurs, constructions restent les éléments les plus visibles).
- **Histoire** : les deux Bustus sont des **frères jumeaux** qui se disputent l'empire de leur père. Elle est racontée par le décor seulement (et une phrase sur la page Steam), sans texte en jeu.
- Centre : ancien forum en ruine où gît la **statue géante du père**, tombée en morceaux : sa tête couchée dans l'herbe (on peut grimper dessus), sa main ouverte qui sert de piédestal aux objets rares, des colonnes cassées. Ponts en planches.
- **Le ciel suit les phases** (lumière, couleurs, effets ; aucun effet sur le jeu) :

| Phase | Ambiance |
| --- | --- |
| Préparation et début de partie | Grand beau temps, ciel bleu |
| Montée en tension (15 min) | Coucher de soleil orangé, ombres longues |
| Mort subite (25 min) | Orage : ciel sombre, éclairs, petits morceaux de falaise qui se détachent sous les îles (cosmétique) |

  La lisibilité passe avant l'ambiance : même pendant l'orage, couleurs d'équipe, buste et joueurs restent bien éclairés.
- **Décor vivant** (v1.23, visuel et sonore seulement, calculé sur chaque PC, jamais confondable avec un joueur ou un projectile) :
  - ciel : vols d'oiseaux en V, nuages qui dérivent, montgolfière à l'effigie de Bustus au loin, feuilles et pétales au vent ;
  - îles : oiseaux posés qui s'envolent quand on approche, papillons, eau des fontaines, petits cailloux qui tombent des bords ;
  - coucher de soleil : lucioles, torches qui s'allument ;
  - orage : éclairs au loin avec tonnerre en retard, pluie arrêtée par les toits, vent fort ; les oiseaux ont quitté l'île ;
  - joueurs et Bustus : poussière sous les pas ; Bustus cligne des yeux, bâille et suit un oiseau du regard quand il est seul.
  « Réduire les flashs et clignotements » supprime le flash de l'éclair et adoucit son dessin.
- Équipes : **bleu contre orange**. Tout ce qui appartient à une équipe (personnages, défenses, projectiles) porte sa couleur.
- Personnages : **petits légionnaires** un peu ridicules (maquette : `docs/art/players_lineup.png`). Gros yeux exorbités, casque en métal avec un grand **plumet aux couleurs de l'équipe** (lisible de loin), tunique, cape et jupe d'équipe, ceinture de cuir, sandales. Même silhouette et même taille pour les deux équipes ; seules les couleurs changent. Le visage reste neutre (crème), l'équipe se lit au plumet, au torse et à la cape.
- **Première personne** (v1.24) : on voit ses deux bras (manche d'équipe, brassard, main) tenir l'objet, le préparer, frapper, lancer, tendre l'arc ou donner un coup de poing. Au repos et en visant, rien ne cache le viseur. Les autres joueurs voient les mêmes gestes ; les gros objets se portent à deux mains. Chaque objet a le même modèle dans l'image d'interface, en main et au sol.
- **Coups** (v1.24) : étoile et étincelles de bande dessinée à chaque coup qui touche, onde au sol pour le maillet et la bombe, fumée en volutes solides, arme qui se bloque un instant dans sa cible. L'étoile disparaît avec « Réduire les flashs et clignotements ».
- Buste : voir section 11.1.
- Assets : packs gratuits (Kenney, Quaternius, KayKit, licence à vérifier) et modèles simples faits dans Blender. Éviter les assets générés par IA (déclaration obligatoire sur Steam).
- **Rendu** (critères ajoutés en v1.20, dans l'esprit de Moon Sweepers) :
  - **Style** : low poly stylisé, propre et moderne, avec des **arêtes nettes et chanfreinées** (bevel) et des surfaces
    simples, sans surcharge de micro-détails. Lumière progressive, reflets et léger grain selon la matière, contours à peine visibles
    (v1.22, remplace le cel-shading) ; le chanfrein accroche la lumière
    sur les arêtes.
  - **Éclairage** : lumière directionnelle franche pour des ombres nettes ; lumière ambiante bleutée et froide dans
    les ombres ; brouillard de profondeur sous les îles (le vide s'efface dans le bleu).
  - **Post-traitement** : bloom léger, réservé aux éléments émissifs (torches, fissures du buste, ponts et zones
    actives) ; occlusion ambiante (AO) subtile.
  - **Priorité** : lisibilité en jeu, cohérence de la palette et retour visuel clair passent avant la complexité
    géométrique.
- Priorité visuelle aux **effets** : particules et léger tremblement d'écran à l'impact, traînées derrière les projectiles, ralenti sur la chute du buste, sons cartoon et cris exagérés en ragdoll.
- Liste de référence des retours visuels et sonores de chaque action : `docs/AUDIO_VFX.md`. Interface et écrans : `docs/UI.md`.

### 11.1 Le buste : Bustus

Le buste est la mascotte du jeu. C'est un **personnage**, pas un décor : il réagit à tout ce qui lui arrive, ce qui rend son état lisible d'un coup d'œil et crée des moments drôles à clipper.

**Apparence**
- Un buste « antique » de grand empereur imbu de lui-même, en low poly : énorme mâchoire carrée, nez démesuré, menton relevé, petits yeux hautains, couronne de lauriers, toge drapée sur les épaules. Environ 4 m de haut, sur une colonne-socle.
- Le même modèle pour les deux équipes : marbre blanc, avec les lauriers, la toge et les yeux aux couleurs de l'équipe (**Bustus bleu** et **Bustus orange**). Même silhouette et mêmes zones de frappe des deux côtés : la **tête** est la zone « haut du buste » (+7° au maillet) et les **épaules** sont la zone « base » (+4°).
- Il s'appelle **Bustus**. Le nom ne se traduit pas, ses cris sont en charabia : rien à localiser.

**Expressions selon l'inclinaison** (tous les joueurs les voient, en plus de la jauge)

| Inclinaison | Expression | Son |
| --- | --- | --- |
| 0 à 10° | Hautain, il suit des yeux l'adversaire le plus proche | Petit « hmpf » méprisant quand un adversaire approche |
| 10 à 20° | Sourcils levés, inquiet | Marmonnements |
| 20 à 30° | Paniqué, gouttes de sueur | Gémissements |
| 30 à 35° | Terrifié, bouche grande ouverte | Cri d'alarme : prévient les défenseurs |
| Chute | Long cri au ralenti, il se brise en quelques gros morceaux à l'impact | Cri, puis fracas |

**Autres réactions**
- Coup reçu : grimace d'une demi-seconde, « bonk » sonore, léger tremblement.
- Redressé par un défenseur : soupir de soulagement.
- Sous la cloche de verre : il a le nez écrasé contre la vitre.
- Filet de sécurité déclenché : air incrédule, puis rire nerveux.
- Mort subite : fissures sur le socle, il transpire en permanence.
- Écran de résultats : le Bustus gagnant ricane, celui de l'équipe perdante est montré en morceaux.

**Image du jeu** : les deux Bustus face à face, front contre front, servent de logo et de visuel principal pour la page Steam.

**Implémentation** : les expressions sont quelques variantes de maillage ou de texture pour les yeux, les sourcils et la bouche, échangées selon l'inclinaison calculée par l'hôte. Aucune synchronisation en plus : chaque client déduit l'expression de l'inclinaison qu'il reçoit déjà.

### 11.2 Moments à clipper

Principe : on ne code pas notre propre système de replay (coûteux en réseau). On s'appuie sur ce qui existe et on met en valeur les moments drôles.

- **Ralenti sur la chute du buste** (section 3) : le seul replay fait par le jeu.
- **Marqueurs Steam** : le jeu ajoute des marqueurs à l'enregistrement de jeu de Steam (API Timeline de Steamworks), pour que les joueurs retrouvent les moments en un clic. À vérifier au jalon M6 : la prise en charge de cette API par la bibliothèque Steam retenue au jalon M2.

| Événement marqué | Importance |
| --- | --- |
| Chute d'un buste (fin de partie) | Mise en avant |
| Filet de sécurité qui sauve un buste | Mise en avant |
| Joueur envoyé dans le vide par le joueur local | Normale |
| Chute du joueur local dans le vide | Normale |
| Boule d'échange réussie, aimant qui vole de l'or | Normale |
| Buste à plus de 30° (cri d'alarme) | Normale |

- **Titres de fin de partie** : l'écran de résultats donne un titre drôle à 3 ou 4 joueurs (un titre par joueur au maximum), choisis parmi ceux dont le score est le plus marquant. L'hôte compte les statistiques pendant la partie.

| Titre | Attribué à |
| --- | --- |
| Coup de grâce | Celui qui a donné le dernier coup au buste adverse |
| Agent de voyage | Le plus de joueurs envoyés dans le vide |
| Parachutiste sans parachute | Le plus de chutes dans le vide |
| Kiné de Bustus | Le plus d'inclinaison retirée à son propre buste |
| Sculpteur | Le plus d'inclinaison infligée au buste adverse |
| Architecte | Le plus de pièces posées |
| Démolisseur | Le plus de pièces adverses détruites |
| Banquier | Le plus d'or ramassé |
| Ami douteux | Le plus de coéquipiers poussés |
| Pacifiste | Le moins de coups donnés |

## 12. Architecture technique

- **Moteur** : Unity 6, C#. Utiliser le plugin officiel Unity pour Claude Code et le MCP Unity si disponibles.
- **Réseau** : modèle hôte/client, **l'hôte fait autorité** sur toute la physique et la logique de jeu. Les clients envoient leurs commandes et reçoivent les états. Solution réseau à choisir au jalon M2 après un court essai (par exemple FishNet ou Netcode for GameObjects), avec un transport Steam ; recherches et recommandation (FishNet) dans `docs/TECH.md`.
- **Prédiction côté client** : chaque client prédit son propre déplacement pour qu'il réagisse sans délai (section 4), et l'hôte le corrige si besoin. L'hôte reste l'autorité ; sans prédiction, la latence rendrait les déplacements lourds.
- **Steam** : lobbies et relais réseau Steam (pas de serveur à louer), invitations entre amis. Pendant le développement, utiliser l'App ID de test 480.
- **Physique** : environ 150 objets dynamiques au maximum, mise en veille des objets immobiles. Inventaire et buste gérés comme décrit en sections 4 et 5 pour limiter la synchronisation.
- **Configuration** : un fichier unique d'équilibrage (section 15).
- **Organisation conseillée** : dossiers `Scripts/Player`, `Scripts/Inventory`, `Scripts/Combat`, `Scripts/Bust`, `Scripts/Economy`, `Scripts/Building`, `Scripts/Match`, `Scripts/Network`, `Scripts/UI`, `Config/`.

## 13. Jalons et critères d'acceptation

**M1. Prototype solo (sans réseau, sans graphismes)**
- Arène grise, contrôleur première personne (marcher, sauter, sprinter).
- Barre d'inventaire 5 emplacements avec piles : ramasser, sélectionner, lancer, lâcher.
- Caisse et planche ; coup à main nue qui envoie un mannequin en ragdoll.
- Buste sur socle avec inclinaison (vecteur), jauge et chute à 35°.
- Critères : lancer une caisse est satisfaisant ; faire tomber le buste seul prend 1 à 2 min ; 60 images/s avec 50 caisses.
- Qualité : déplacements fluides validés à la main (section 4) ; chaque action (lancer, impact, coup, ramassage, chute du buste) a un son provisoire et un effet simple ; micro-arrêt sur les coups lourds ; aucune erreur dans la console.

**M2. Réseau 2v2**
- Lobby Steam privé, invitation d'amis, 4 joueurs synchronisés (déplacements, inventaire, objets, buste).
- Critères : partie jouable à 4 sur deux PC distincts, sans désynchronisation visible.
- Qualité : déplacements toujours fluides côté client avec 100 ms de latence simulée (prédiction) ; départ d'un client et de l'hôte gérés proprement ; première session de test entre amis notée dans `docs/PLAYTESTS.md`.

**M3. Combat et économie**
- PV, régénération, mort et réapparition, inventaire au sol ou perdu.
- Armes de la section 6 (pioche comprise) et objets rares de la section 7, générateurs, or, boutique, tir allié sans dégâts, invulnérabilité de réapparition.
- Qualité : chaque arme a sa prise d'élan, son impact, son son ; la boutique explique pourquoi un article est grisé ; l'or ramassé se voit et s'entend.

**M4. Construction**
- Pose libre des défenses et pièces de la section 9 partout sur la carte, avec les 3 garde-fous, synchronisée en réseau.
- Résistance et destruction de toutes les pièces ; pose par-dessus les constructions adverses.
- Qualité : l'aperçu de pose dit clairement si on peut poser et sinon pourquoi ; une pièce abîmée montre son état (fissures) ; casser une pièce est satisfaisant (morceaux, son) sans faire chuter les performances.

**M5. Partie complète**
- Phases (préparation, milieu, montée en tension, mort subite), conditions de victoire, replay de la chute, écran de résultats.
- Formats 1v1, 2v2, 3v3. Titres de fin de partie (section 11.2).
- Bac à sable : la carte sans chrono ni adversaire, tout gratuit, avec un Bustus d'entraînement qui se relève tout seul après sa chute. C'est d'abord un outil de test, mais il est aussi accessible aux joueurs depuis le menu, seul ou entre amis, sous le nom « Entraînement ». Ce n'est pas un tutoriel : pas de consignes, pas de défis.
- Bouton Revanche en fin de partie (section 3).
- Qualité : transitions courtes et propres entre menu, lobby, partie et résultats ; parties complètes jouées entre amis sans bug bloquant.

**M6. Finitions et sortie**
- Effets, sons, menus, réglages (sensibilité, touches, réduction des effets de caméra), page Steam, build de sortie.
- Marqueurs de l'enregistrement de jeu Steam (section 11.2).
- Astuces courtes sur l'écran de chargement et pendant la préparation (par exemple « La pioche casse les murs 2 fois plus vite que le maillet »), pour apprendre le jeu sans tutoriel.
- Passe de finition générale (sons définitifs, effets, interface), passe de performance sur PC modeste (`docs/QUALITY.md`, section 3) et accessibilité (section 7).
- Bustus complet : modèle final, expressions, réactions et sons (section 11.1). Jusque-là, un buste gris simple suffit.

## 14. Hors périmètre (ne pas implémenter sans demande)

- Lobbies publics, matchmaking automatique, classement Elo.
- Chat vocal de proximité.
- DLC cosmétiques payants.
- Skins et progression par expérience (en attente de validation, section 17).
- Tutoriel, bots, plusieurs cartes, autres modes de jeu.
- Succès Steam, Steam Workshop, support manette.
- Caméra du tueur et replay des dernières secondes (remplacés par les marqueurs Steam, section 11.2).
- Objets du catalogue (section 16) non listés dans les sections 6 à 9, dont le bélier à deux.

## 15. Valeurs d'équilibrage de départ

**Depuis le M1, les valeurs vivent dans `unity/Assets/_Project/Config/balance.json`**, le seul fichier d'équilibrage du jeu. Le bloc ci-dessous garde les valeurs de départ comme référence de conception ; en cas d'écart, c'est `balance.json` qui fait foi. Un test automatique (`tests/`) vérifie que chaque clé du fichier correspond à un champ du code.

```json
{
  "player": { "maxHp": 100, "regenDelaySec": 5, "regenPerSec": 5, "respawnSec": 5, "respawnInvulnSec": 2, "ragdollSec": 1.5, "friendlyDamage": false,
              "inventorySlots": 5, "maxStack": 99, "goldSlot": true },
  "match": { "prepSec": 120, "tensionAtSec": 900, "suddenDeathAtSec": 1500, "startPlanksPerPlayer": 4, "startGoldPerPlayer": 20, "voidCreditSec": 6,
             "defaultTeamSize": 2, "maxTeamSize": 3, "trainingBustResetSec": 3, "endTitlesCount": 4, "tipEverySec": 8 },
  "bust": { "fallAngleDeg": 35, "recoverDelaySec": 20, "recoverDegPerSec": 1, "pushBackDegPerSec": 3,
            "malletTopDeg": 6, "malletBaseDeg": 3.5, "bombDeg": 12, "bombRangeM": 2, "lightHitDeg": 2, "batHitDeg": 1.5, "handHitDeg": 0,
            "reinforcedFactor": 0.7, "wedgeFactor": 0.5, "suddenDeathFactor": 2, "safetyNetResetDeg": 20 },
  "economy": { "baseGenIntervalPerPlayerSec": 4, "baseGenUpgradeFactor": 1.5, "centerGenSpeedFactor": 1.5, "tensionGenFactor": 1.5, "prepGenFactor": 2,
               "rareSpawnSec": 90, "rareSpawnTensionSec": 60 },
  "weapons": {
    "hand":   { "damage": 8,  "knockbackM": 1.5, "cooldownSec": 0.4, "structureDamage": 1, "price": 0 },
    "pickaxe":{ "damage": 15, "knockbackM": 2,  "cooldownSec": 0.8, "structureDamage": 9, "price": 12 },
    "bat":    { "damage": 15, "knockbackM": 4,  "cooldownSec": 0.45, "structureDamage": 2, "price": 10 },
    "mallet": { "damage": 30, "knockbackM": 8, "cooldownSec": 1.2, "structureDamage": 8, "price": 25 },
    "bow":    { "damageMin": 15, "damageMax": 35, "chargeSec": 1, "knockbackM": 2, "structureDamage": 2, "price": 15 },
    "brick":  { "damage": 10, "structureDamage": 2, "pricePer3": 3 },
    "crate":  { "damage": 15, "structureDamage": 2, "price": 2 },
    "bomb":   { "damage": 50, "radiusM": 4, "fuseSec": 3, "structureDamage": 60 }
  },
  "rareItems": {
    "pool": ["bomb", "bowlingBall", "magnet", "swapBall"],
    "bowlingBall": { "damage": 20, "knockbackM": 8, "structureDamage": 10, "bustDeg": 6, "despawnIdleSec": 10 },
    "magnet":      { "durationSec": 5, "radiusM": 10 },
    "swapBall":    { "maxRangeM": 30 }
  },
  "shop": { "planks4": 3, "arrows5": 5, "fan": 15, "stoneWall": 6, "teamDoor": 8, "slipperyFloor": 8, "trampoline": 15,
            "glassBell": 20, "safetyNet": 25, "platform": 2, "ramp": 2, "baseGenUpgrade": 30, "reinforcedPedestal": 20 },
  "building": { "maxPiecesPerTeam": 150, "maxHeightM": 12, "noBuildRadiusM": 3, "plankHeightM": 1, "stoneWallHeightM": 2.5,
    "reachM": 6, "stackReachM": 9, "stackAimFraction": 0.6, "gridM": 1, "rotateStepDeg": 90, "pieceWidthM": 2, "plankThicknessM": 0.2, "stoneWallThicknessM": 0.5,
    "platformThicknessM": 0.2, "rampRunM": 2, "rampRiseM": 1,
    "doorThicknessM": 0.3, "slipperyThicknessM": 0.1, "trampolineHeightM": 0.4, "fanWidthM": 1, "fanHeightM": 1.2, "fanDepthM": 0.6,
    "pedestalRadiusM": 1.5, "pedestalHeightM": 1, "wedgeSnapRangeM": 1.2, "glassBellWidthM": 4.4, "glassBellHeightM": 5,
    "safetyNetWidthM": 4, "safetyNetHeightM": 1.2, "safetyNetThicknessM": 0.15, "safetyNetOffsetM": 2.6, "bustPieceRangeM": 8,
    "wedgeContactM": 0.15, "bustPieceAttachM": 0.6,
    "jointOverlapM": 0.3, "sceneryOverlapM": 0.5 },
  "defenses": { "slipperyPushSpeed": 4, "slipperyControl": 0.3, "trampolineKnockbackM": 10, "trampolineAngleDeg": 55,
    "fanRangeM": 6, "fanPlayerSpeed": 4, "fanObjectAccel": 25, "doorOpenDistanceM": 2 },
  "structureHp": { "plank": 10, "stoneWall": 60, "teamDoor": 30, "slipperyFloor": 10, "trampoline": 6,
                   "glassBell": 40, "safetyNet": 20, "fan": 15, "platform": 10, "ramp": 15 },
  "combat": { "momentumMaxBonus": 0.3, "knockbackControl": 0.5, "attackBufferSec": 0.2 },
  "feel": { "hitStopHeavySec": 0.06, "screenShakeHeavy": 0.25, "soundPitchVariation": 0.08 },
  "movement": { "walkSpeed": 6, "sprintSpeed": 9, "jumpHeightM": 1.2, "stepHeightM": 0.5, "accelTimeSec": 0.08, "stopTimeSec": 0.06,
                "airControl": 0.7, "coyoteTimeSec": 0.12, "jumpBufferSec": 0.1 }
}
```

Les valeurs `movement` sont des suggestions à régler en test. Les prix de la plateforme et de la rampe, la limite de pile, le générateur amélioré, la pioche et toutes les résistances (`structureHp`, `structureDamage`) sont des valeurs de départ, choisies par logique, à régler en test.

## 16. Catalogue d'idées (après le lancement, après tests)

Offensifs : grappin (12 or), bombe collante, boomerang, catapulte portable (peut lancer un coéquipier), souffleur, ballon gonflable (8 or), mousse expansive (plateforme temporaire 20 s, n'importe où), lance-filet, gant de gravité, bélier à deux (+10° sur le buste, retiré du lancement en v1.1).

Défensifs : bouclier portable (parade qui renvoie les projectiles), mur gonflable, buste leurre, cage du buste, fil piège, pendule, flaque de colle, capteur d'alarme, téléporteur de retour.

Mécaniques : objets qui se combinent grâce à la physique commune (bombe + ballon = bombe volante), lancer son coéquipier, saut à la bombe, parade, points faibles du buste, sabotage du générateur adverse, ponts éclairs en mousse (plus rapides qu'un pont construit pièce par pièce), événements de carte (vent latéral, gravité basse 30 s, pluie d'objets rares).

## 17. Questions encore ouvertes

- Idées proposées, pas encore validées : progression par expérience débloquant les skins (retirée du jalon M5 en v1.1).
- Points d'équilibrage corrigés en v1.6, à confirmer en test (`tools/balance_check.py`) :
  - socle renforcé à 20 or : un joueur seul peut l'acheter dès la préparation depuis la v1.27 (20 or de départ), et il faut alors 9 coups de maillet au lieu de 6 ;
  - générateur central à 45 or/min, moins que les 60 or/min des quatre joueurs de 2v2 sur leurs bases : le centre reste intéressant sans décider seul de la partie ;
  - objets rares toutes les 90 s (60 s en montée en tension) : environ 19 avant la mort subite au lieu de 41.

## 18. Historique des versions

- **v1.29 (18/12/2026)** : après un essai à deux (retours d'un ami de l'utilisateur) : générateurs 1,5 fois plus rapides, murs, planches, plateformes, rampes et portes moins chers ; corps à corps plus nerveux : moins de recul (maillet 12 → 8 m, batte 6 → 4 m, élan +30 %), coups plus rapprochés et moins forts, poing à 8 dégâts, contrôle partiel et riposte pendant un recul, clic anticipé, joueurs qui ne se bloquent plus ; buste et constructions réglés pour tomber aussi vite qu'avant.
- **v1.28 (18/12/2026)** : flèche de direction sur l'aperçu de pose du ventilateur, du sol glissant et du trampoline (section 9) ; demandée par l'utilisateur.
- **v1.27 (17/12/2026)** : 20 or de départ au lieu de 10 et or deux fois plus rapide en préparation, murs qui s'empilent depuis le sol (section 9), les deux bases reçoivent les mêmes objets en miroir (12 caisses, 6 planches, 6 briques) ; demandés par l'utilisateur après un essai à deux.
- **v1.26 (17/12/2026)** : pioche moins rapide contre les constructions (9 au lieu de 15), or produit dans les bases dès la préparation (section 8), ramassage en marchant : E prend l'objet visé, sinon le plus proche de la visée ou des pieds, et E maintenu ramasse au passage ; demandés par l'utilisateur après un essai à deux.
- **v1.25 (16/12/2026)** : emplacement réservé à l'or et quantités affichées (section 4), pose des pièces sans trous (section 9), pièces posées plus détaillées, demandés par l'utilisateur.
- **v1.24 (16/12/2026)** : mains visibles en première personne et coups plus marqués (section 11), demandés par l'utilisateur.
- **v1.23 (16/12/2026)** : décor vivant (section 11), liste entière validée par l'utilisateur.
- **v1.22 (16/12/2026)** : rendu rapproché de Moon Sweepers à la demande de l'utilisateur (section 11) : lumière douce et matières au lieu du cel-shading à contours noirs ; herbe, fleurs et vent. À confirmer par l'utilisateur sur captures.
- **v1.21 (15/12/2026)** : règles des défenses validées au M4 (section 9) : sens de poussée des défenses à effet, valeurs du sol glissant, du trampoline et du ventilateur, cloche et filet accrochés au buste de son équipe à moins de 8 m, filet détruit par une bombe sans effet dans la même explosion.
- **v1.20 (15/12/2026)** : critères de rendu (section 11) : low poly chanfreiné propre, lumière directionnelle franche et ambiance froide dans les ombres, brouillard sous les îles, bloom léger sur les émissifs, AO subtile ; la lisibilité passe avant la géométrie.
- **v1.19 (14/12/2026)** : déplacements « Vivant » choisis dans le terrain d'essai : accélérations souples, légère inertie, caméra et arme vivantes, sons de pas, caméra qui glisse sur les marches (section 4, `balance.json`).
- **v1.18 (14/12/2026)** : quatre mécaniques de skill validées : s'accroupir sans tomber du bord, coup à la tête ×1,5, élan (projection selon la vitesse du frappeur), aucun avantage à viser en sautant (section 4).
- **v1.17 (14/12/2026)** : principe « skill, fluide et lisible » (aucun hasard dans le combat, zone de touche identique à la silhouette, coups lisibles, compensation de latence) ; personnages en petits légionnaires (sections 4 et 11).
- **v1.16 (14/12/2026)** : confort de construction : orientation automatique, accroche intelligente, aperçu vert ou rouge avec la raison ; pas d'annulation de pose (section 9).
- **v1.15 (14/12/2026)** : histoire des Bustus jumeaux et statue du père au centre ; ciel qui suit les phases de la partie (section 11).
- **v1.14 (14/12/2026)** : direction artistique : thème « le petit empire de Bustus » en cel-shading avec contours (section 11, maquettes dans `docs/art/`).
- **v1.13 (14/12/2026)** : langues au lancement : français et anglais, textes dans des tables de traduction testées.
- **v1.12 (14/12/2026)** : retours visuels et sonores de chaque action (`docs/AUDIO_VFX.md`), interface et maquette de l'écran de jeu (`docs/UI.md`) ; question des langues ajoutée (section 17).
- **v1.11 (14/12/2026)** : exigence de qualité (section 0 et `docs/QUALITY.md`) ; critères de qualité pour chaque jalon (section 13) ; hôte qui quitte ; réglages des sensations de jeu (`feel`).
- **v1.10 (14/12/2026)** : objets rares qui ne s'accumulent pas sur le piédestal ; on peut casser ses propres pièces ; nombre de titres de fin de partie dans la configuration.
- **v1.9 (14/12/2026)** : une seule route fixe (base, pont, centre, pont, base) au lieu de trois ; les contournements se construisent ; tremplins gardés ; pas de construction hors de sa base pendant la préparation.
- **v1.8 (14/12/2026)** : prédiction côté client des déplacements (section 12) ; recherches techniques dans `docs/TECH.md`.
- **v1.7 (14/12/2026)** : sensations de déplacement (section 4) : très fluide, accélération quasi immédiate, contrôle en l'air, saut tolérant ; vitesses relevées (marche 6 m/s, sprint 9 m/s) ; chemins reliés entre eux et tremplins de base vers le centre (section 10).
- **v1.6 (14/12/2026)** : équilibrage : socle renforcé à 20 or, générateur central à ×1,5 (30 or/min), objets rares toutes les 90 s (60 s en montée en tension).
- **v1.5 (14/12/2026)** : bouton Revanche (mêmes équipes ou équipes mélangées) ; bac à sable ouvert aux joueurs sous le nom « Entraînement », sans tutoriel ; astuces de chargement ; points d'équilibrage à surveiller (section 17).
- **v1.4 (14/12/2026)** : moments à clipper (section 11.2) : marqueurs de l'enregistrement de jeu Steam et titres de fin de partie ; caméra du tueur et replay des dernières secondes hors périmètre ; titre « Bust Wars » gardé après vérification sur Steam.
- **v1.3 (14/12/2026)** : objets rares du lancement (bombe, boule de bowling, aimant, boule d'échange) ; identité du buste : Bustus, mascotte expressive qui réagit à son inclinaison (section 11.1).
- **v1.2 (14/12/2026)** : tout se détruit (points de résistance par pièce, dégâts aux constructions par arme) et tout se contourne (pose par-dessus les constructions adverses, hauteurs franchissables) ; nouvelle arme : la pioche ; cloche de verre qui bloque toute inclinaison ; tir allié qui pousse sans blesser ; 2 s d'invulnérabilité à la réapparition ; générateur de base proportionnel à la taille de l'équipe.
- **v1.1 (14/12/2026)** : tout s'empile sauf les armes (flèches dans leur propre pile) ; 4 planches de départ par joueur ; inclinaison du buste en vecteur, victoire à 35° pile, pousser ne fait que redresser, main nue sans effet sur le buste ; règles des cales et du filet de sécurité ; montée en tension à 15 min et mort subite à 25 min (effritement défini) ; construction autour du buste adverse autorisée ; bélier, skins et progression sortis du lancement ; prix de la plateforme et de la rampe ; générateur amélioré et partage de l'or du générateur définis.
- **v1.0 (14/12/2026)** : version initiale.
