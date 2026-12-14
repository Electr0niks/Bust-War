# Bust Wars : document de conception pour l'agent de développement

Version 1.0 du 14/12/2026. Ce document est la source de vérité du projet. En cas de doute, suivre ce document ; si une information manque, poser la question au lieu d'inventer.

## 0. Règles de travail pour l'agent

- Avancer **jalon par jalon** (section 13). Ne pas commencer un jalon tant que les critères du précédent ne sont pas validés par un humain.
- **Ne rien implémenter de la section 14 (hors périmètre)** sans demande explicite.
- Toutes les valeurs numériques d'équilibrage (dégâts, prix, durées, angles…) vont dans **un seul fichier de configuration** (ScriptableObject ou JSON), jamais en dur dans le code. Les valeurs de la section 15 sont les valeurs de départ.
- Garder le code simple et lisible : une responsabilité par script, noms explicites en anglais, commentaires courts en anglais.
- Le jeu est multijoueur dès la conception : toute logique de gameplay doit pouvoir tourner côté hôte (autorité serveur), même pendant les jalons solo.
- Commits Git fréquents, un commit par fonctionnalité qui marche.
- Les sensations de jeu se règlent à la main par un humain : exposer les paramètres dans l'inspecteur ou le fichier de config pour qu'ils soient faciles à ajuster.

## 1. Résumé du jeu

Bust Wars est un party game multijoueur compétitif en **première personne**, en équipes (**2v2 en mode standard**, 1v1 et 3v3 possibles). Chaque équipe a une base sur une île flottante, avec un **buste géant posé sur un socle au bord du vide**. Le but : **faire tomber le buste adverse** tout en protégeant le sien. Les joueurs récoltent de l'or, achètent armes, objets et défenses, construisent librement leur base et se projettent dans le vide.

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
| Inventaire | Barre de 5 emplacements |
| Vie | 100 PV, régénération après 5 s sans dégâts |
| Combat | Les coups retirent de la vie **et** projettent la cible (projection fixe par arme) |
| Mort | Par PV à zéro (inventaire au sol, ramassable) ou chute dans le vide (inventaire perdu) |
| Victoire | Le buste adverse bascule (inclinaison au-delà de 35°) et touche le sol hors du socle |
| Construction | Libre, à tout moment, partout sur la carte (3 garde-fous, section 9) |
| Joueur qui quitte | Rien : la partie continue, aucune compensation |
| Équipe en difficulté | Aucune aide (pas de bonus d'or ni de rattrapage) : jeu purement compétitif |
| Thème | Aucun thème narratif : arène stylisée low poly, bleu contre orange |
| Parties au lancement | Entre amis uniquement (lobbies privés Steam) |

## 3. Déroulement d'une partie

1. **Préparation (2 min)** : chaque équipe pose ses premières défenses avec un stock de départ (8 planches par équipe, 10 or par joueur). Une barrière au centre empêche de traverser.
2. **Milieu de partie** : les générateurs produisent de l'or, les objets rares apparaissent au centre, les bases se renforcent. On attaque, on défend, on reconstruit.
3. **Montée en tension (à 20 min)** : générateurs ×1,5, objets rares plus fréquents.
4. **Mort subite (à 35 min)** : les socles s'effritent, l'inclinaison infligée aux bustes compte double, jusqu'à ce qu'un buste tombe.

Fin de partie : replay au ralenti de la chute du buste (3 s), puis écran de résultats.

## 4. Joueur

### Commandes (clavier AZERTY par défaut, remappables)

| Touche | Action |
| --- | --- |
| ZQSD | Se déplacer |
| Espace | Sauter |
| Maj | Sprinter |
| E | Ramasser l'objet visé (premier emplacement libre) |
| 1 à 5 / molette | Choisir l'emplacement actif |
| Clic gauche | Utiliser, frapper ou lancer l'objet en main |
| Clic droit (maintenu) | Charger un lancer ou un tir plus fort |
| G | Lâcher l'objet en main devant soi |
| R | Pivoter une pièce en mode construction |
| Clic gauche, main vide | Pousser / frapper (5 dégâts, faible projection) |

### Règles

- Inventaire : 5 emplacements, un objet par emplacement, **sauf l'or qui s'empile dans un seul emplacement**. L'objet sélectionné est visible en main.
- Un objet rangé n'est qu'une donnée (identifiant + quantité). Il ne redevient un objet physique qu'une fois lâché ou lancé.
- Vie : 100 PV. Après 5 s sans dégâts, +5 PV par seconde.
- Ragdoll : un coup fort ou un objet lancé fort envoie la cible en ragdoll 1,5 s. La caméra suit le corps, avec une option dans les réglages pour réduire l'effet.
- Mort par les coups : tout l'inventaire (armes, objets, or) tombe au sol à l'endroit de la mort, ramassable par n'importe qui.
- Chute dans le vide : tout l'inventaire est perdu.
- Réapparition dans sa base après 5 s, à main nue, PV au maximum.
- Alerte à l'écran quand un adversaire touche le socle de son propre buste.

## 5. Le buste et son inclinaison

- Le buste n'a pas de PV. Chaque coup lourd le fait **pencher** ; il bascule au-delà de **35°**.
- Après 20 s sans être touché, il se redresse de 1° par seconde.
- Les défenseurs peuvent le redresser en le poussant ou en le frappant de l'autre côté, et le caler avec des planches.
- Une jauge d'inclinaison des deux bustes est toujours visible à l'écran.
- **Implémentation** : l'inclinaison est une valeur calculée par l'hôte et appliquée à la rotation du buste (pas de simulation physique complète). Quand l'angle dépasse 35°, le buste devient un rigidbody physique pour une chute spectaculaire, et la victoire est déclarée.

| Action sur le buste | Inclinaison ajoutée |
| --- | --- |
| Coup de maillet en haut du buste | +7° |
| Coup de maillet à la base | +4° |
| Bélier porté à deux | +10° |
| Bombe à moins de 2 m | +12°, dans le sens opposé à la bombe |
| Caisse lancée ou coup de batte | +2° |
| Défenseur qui pousse dans l'autre sens | −3° par seconde |

Modificateurs : socle renforcé −30 % sur chaque inclinaison ; mort subite ×2. Environ 5 coups de maillet bien placés suffisent pour un buste non défendu.

## 6. Armes

Aucune arme ne tire en automatique. Les projectiles suivent une trajectoire courbe (gravité), sans aide à la visée. Seuls les coups lourds font vraiment bouger le buste.

| Arme | Type | Dégâts | Projection | Cadence | Prix (or) |
| --- | --- | --- | --- | --- | --- |
| Main nue | Corps à corps | 5 | Faible (2 m) | Rapide | Gratuit |
| Batte | Corps à corps | 20 | Forte (6 m) | 1 coup / 0,6 s | 10 |
| Maillet géant | Corps à corps | 40 | Très forte (12 m) | 1 coup / 1,5 s | 25 |
| Arc | Distance | 15 à 35 selon la charge | Faible (2 m) | Charge complète en 1 s | 15, plus 1 par flèche |
| Brique (lancée) | Distance | 10 | Moyenne | Selon l'objet | 3 les 3 |
| Caisse (lancée) | Distance | 15 | Moyenne | Selon l'objet | 2 |
| Bombe à retardement | Distance / posée | 50 en zone (rayon 4 m) | Très forte | Explose après 3 s | Rare, centre uniquement |

Une arme occupe un emplacement d'inventaire.

## 7. Objets et apparitions

- Objets courants (caisse, brique, planche, ventilateur) : achetés à la boutique de sa base.
- Objets rares (bombe) : apparaissent seulement au centre, environ toutes les 45 s (25 s en montée en tension), annoncés à l'écran.
- Ventilateur : posé, pousse en continu objets et joueurs en face de lui.

## 8. Économie

- **Générateur de base** : 1 pièce d'or physique toutes les 3 s, à ramasser dans sa base.
- **Générateur central** : environ 3 fois plus rapide, accessible aux deux équipes.
- L'or est **personnel**, empilé dans un emplacement de la barre. On peut le lâcher (G) pour le donner à un coéquipier.
- **Boutique** : un comptoir dans chaque base, onglets Armes, Objets, Défenses, Équipe. Un clic achète ; l'objet va dans le premier emplacement libre. Article trop cher : bouton grisé.

| Article (Objets / Équipe) | Prix (or) |
| --- | --- |
| Caisse | 2 |
| 3 briques | 3 |
| 4 planches | 4 |
| Ventilateur | 15 |
| Générateur de base amélioré (équipe) | 30 |
| Socle renforcé (équipe) | 40 |

## 9. Défenses et construction

Chaque défense a sa contre-mesure : il n'existe pas de base parfaite. Aucun style de base n'est imposé, chaque équipe invente la sienne.

| Défense | Rôle | Se contre avec | Prix (or) |
| --- | --- | --- | --- |
| Planches (lot de 4) | Barrière légère, cale le buste | Maillet, bombe | 4 |
| Mur en pierre | Barrière lourde | Bombe | 12 |
| Porte d'équipe | Laisse passer seulement son équipe | Maillet (3 coups) | 10 |
| Sol glissant | Fait glisser les assaillants vers le bord | Sauter par-dessus | 8 |
| Trampoline éjecteur | Renvoie l'assaillant, souvent dans le vide | Flèche, ou contourner | 15 |
| Cloche de verre | Protège le buste, se brise après plusieurs coups | Coups répétés | 20 |
| Filet de sécurité | Rattrape le buste une fois s'il tombe | Maillet pour le couper | 25 |
| Rampe, plateforme | Pièces de structure (tours, chicanes) | Maillet, bombe | À définir |

Règles :

- Construction possible à tout moment et **partout sur la carte** : ponts vers la base adverse, tours au centre, rampes pour atteindre le buste ennemi.
- Trois garde-fous seulement : pas de construction à moins de 3 m d'un point de réapparition ou d'une boutique ; hauteur maximale de 12 m au-dessus des îles ; 150 pièces posées au maximum par équipe (performances réseau).
- Pose : sélectionner la pièce dans la barre, aperçu transparent aligné sur une grille, R pour pivoter, clic gauche pour poser.
- Les défenses sont **statiques** tant qu'elles tiennent ; elles ne deviennent des morceaux physiques qu'en cassant (allège le réseau).
- Les bases ne sont jamais remises à zéro pendant la partie.

## 10. Carte

- Une arène symétrique, taille fixe, équilibrée pour le 2v2. Environ 15 s de course d'une base à l'autre.
- **Deux bases** sur des îles face à face : boutique, générateur d'or, point de réapparition, buste sur son socle au fond, au bord du vide.
- **Une île centrale légèrement surélevée** : générateur d'or rapide, apparition des objets rares, meilleur poste de tir pour l'arc.
- **Trois chemins** entre les bases : pont central direct mais étroit et exposé ; passage nord plus long mais protégé ; plateformes sud, les plus rapides, à franchir en sautant. Les joueurs peuvent construire leurs propres chemins.
- **Du vide tout autour** : poussées et explosions font tomber les joueurs.
- Une barrière au centre pendant la préparation.

## 11. Direction artistique

- Pas de thème : arène stylisée low poly, formes simples, couleurs franches, peu de textures, îles flottantes dans le ciel.
- Équipes : **bleu contre orange**. Tout ce qui appartient à une équipe (personnages, défenses, projectiles) porte sa couleur.
- Personnages : silhouettes simples et un peu ridicules.
- Buste : buste géant aux formes géométriques simples, reconnaissable de loin.
- Assets : packs gratuits (Kenney, Quaternius, KayKit, licence à vérifier) et modèles simples faits dans Blender. Éviter les assets générés par IA (déclaration obligatoire sur Steam).
- Priorité visuelle aux **effets** : particules et léger tremblement d'écran à l'impact, traînées derrière les projectiles, ralenti sur la chute du buste, sons cartoon et cris exagérés en ragdoll.
- Cel-shading possible plus tard (shader).

## 12. Architecture technique

- **Moteur** : Unity 6, C#. Utiliser le plugin officiel Unity pour Claude Code et le MCP Unity si disponibles.
- **Réseau** : modèle hôte/client, **l'hôte fait autorité** sur toute la physique et la logique de jeu. Les clients envoient leurs commandes et reçoivent les états. Solution réseau à choisir au jalon M2 après un court essai (par exemple FishNet ou Netcode for GameObjects), avec un transport Steam.
- **Steam** : lobbies et relais réseau Steam (pas de serveur à louer), invitations entre amis. Pendant le développement, utiliser l'App ID de test 480.
- **Physique** : environ 150 objets dynamiques au maximum, mise en veille des objets immobiles. Inventaire et buste gérés comme décrit en sections 4 et 5 pour limiter la synchronisation.
- **Configuration** : un fichier unique d'équilibrage (section 15).
- **Organisation conseillée** : dossiers `Scripts/Player`, `Scripts/Inventory`, `Scripts/Combat`, `Scripts/Bust`, `Scripts/Economy`, `Scripts/Building`, `Scripts/Match`, `Scripts/Network`, `Scripts/UI`, `Config/`.

## 13. Jalons et critères d'acceptation

**M1. Prototype solo (sans réseau, sans graphismes)**
- Arène grise, contrôleur première personne (marcher, sauter, sprinter).
- Barre d'inventaire 5 emplacements : ramasser, sélectionner, lancer, lâcher.
- Caisse et planche ; coup à main nue qui envoie un mannequin en ragdoll.
- Buste sur socle avec inclinaison, jauge et chute au-delà de 35°.
- Critères : lancer une caisse est satisfaisant ; faire tomber le buste seul prend 1 à 2 min ; 60 images/s avec 50 caisses.

**M2. Réseau 2v2**
- Lobby Steam privé, invitation d'amis, 4 joueurs synchronisés (déplacements, inventaire, objets, buste).
- Critères : partie jouable à 4 sur deux PC distincts, sans désynchronisation visible.

**M3. Combat et économie**
- PV, régénération, mort et réapparition, inventaire au sol ou perdu.
- Armes de la section 6, générateurs, or, boutique.

**M4. Construction**
- Pose libre des défenses et pièces de la section 9 partout sur la carte, avec les 3 garde-fous, synchronisée en réseau.

**M5. Partie complète**
- Phases (préparation, milieu, montée en tension, mort subite), conditions de victoire, replay de la chute, écran de résultats.
- Formats 1v1, 2v2, 3v3. Bac à sable pour tester armes et constructions librement.
- Skins à débloquer en jouant.

**M6. Finitions et sortie**
- Effets, sons, menus, réglages (sensibilité, touches, réduction des effets de caméra), page Steam, build de sortie.

## 14. Hors périmètre (ne pas implémenter sans demande)

- Lobbies publics, matchmaking automatique, classement Elo.
- Chat vocal de proximité.
- DLC cosmétiques payants.
- Tutoriel, bots, plusieurs cartes, autres modes de jeu.
- Succès Steam, Steam Workshop, support manette.
- Objets du catalogue (section 16) non listés dans les sections 6 à 9.

## 15. Valeurs d'équilibrage de départ

```json
{
  "player": { "maxHp": 100, "regenDelaySec": 5, "regenPerSec": 5, "respawnSec": 5, "ragdollSec": 1.5, "inventorySlots": 5 },
  "match": { "prepSec": 120, "tensionAtSec": 1200, "suddenDeathAtSec": 2100, "startPlanksPerTeam": 8, "startGoldPerPlayer": 10 },
  "bust": { "fallAngleDeg": 35, "recoverDelaySec": 20, "recoverDegPerSec": 1, "pushBackDegPerSec": 3,
            "malletTopDeg": 7, "malletBaseDeg": 4, "ramDeg": 10, "bombDeg": 12, "bombRangeM": 2, "lightHitDeg": 2,
            "reinforcedFactor": 0.7, "suddenDeathFactor": 2 },
  "economy": { "baseGenIntervalSec": 3, "centerGenSpeedFactor": 3, "tensionGenFactor": 1.5,
               "rareSpawnSec": 45, "rareSpawnTensionSec": 25 },
  "weapons": {
    "hand":   { "damage": 5,  "knockbackM": 2,  "cooldownSec": 0.4 },
    "bat":    { "damage": 20, "knockbackM": 6,  "cooldownSec": 0.6, "price": 10 },
    "mallet": { "damage": 40, "knockbackM": 12, "cooldownSec": 1.5, "price": 25 },
    "bow":    { "damageMin": 15, "damageMax": 35, "chargeSec": 1, "knockbackM": 2, "price": 15, "arrowPrice": 1 },
    "brick":  { "damage": 10, "pricePer3": 3 },
    "crate":  { "damage": 15, "price": 2 },
    "bomb":   { "damage": 50, "radiusM": 4, "fuseSec": 3 }
  },
  "shop": { "planks4": 4, "fan": 15, "stoneWall": 12, "teamDoor": 10, "slipperyFloor": 8, "trampoline": 15,
            "glassBell": 20, "safetyNet": 25, "baseGenUpgrade": 30, "reinforcedPedestal": 40 },
  "building": { "maxPiecesPerTeam": 150, "maxHeightM": 12, "noBuildRadiusM": 3 },
  "movement": { "walkSpeed": 5, "sprintSpeed": 7.5, "jumpHeightM": 1.2 }
}
```

Les valeurs `movement` sont des suggestions à régler en test.

## 16. Catalogue d'idées (après le lancement, après tests)

Offensifs : grappin (12 or), bombe collante, boomerang, catapulte portable (peut lancer un coéquipier), souffleur, ballon gonflable (8 or), mousse expansive (plateforme temporaire 20 s, n'importe où), lance-filet, gant de gravité, bélier à deux.

Défensifs : bouclier portable (parade qui renvoie les projectiles), mur gonflable, buste leurre, cage du buste, fil piège, pendule, flaque de colle, capteur d'alarme, téléporteur de retour.

Mécaniques : objets qui se combinent grâce à la physique commune (bombe + ballon = bombe volante), lancer son coéquipier, saut à la bombe, parade, points faibles du buste, sabotage du générateur adverse, ponts éclairs en mousse (plus rapides qu'un pont construit pièce par pièce), événements de carte (vent latéral, gravité basse 30 s, pluie d'objets rares).

## 17. Questions encore ouvertes

- Idées proposées, pas encore validées : bac à sable servant de tutoriel (buste d'entraînement, défis courts), progression par expérience débloquant les skins, bouton « Revanche » en fin de partie, écran de fin avec titres humoristiques.
