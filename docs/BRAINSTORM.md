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

### Objets rares, propositions du 14/12/2026

Demande : d'autres objets rares que la bombe, inventés pour Bust Wars. Ils apparaissent seulement au centre.
Ce sont des armes : ils ne s'empilent pas.

- **Boule de bowling géante** : on la fait rouler. Elle renverse les joueurs sur son passage, casse les planches,
  et ajoute +6° au buste qu'elle percute. Lourde : on ne peut pas sprinter en la portant.
- **Enclume** : se lance en cloche, à courte portée. 40 dégâts et ragdoll sur un joueur, +8° sur le buste
  si elle tombe dessus par le haut, et elle passe à travers les planches et plateformes. Porteur ralenti.
- **Aimant géant** : pendant 5 s, aspire vers soi tous les objets libres à 10 m (pièces d'or, caisses, briques,
  inventaire d'un mort). Sert à voler l'or du générateur adverse ou à dépouiller un champ de bataille.
- **Fusée à chevaucher** : on l'allume et elle emporte le joueur 3 s en ligne droite (orientée à la souris).
  Elle percute et projette tout ce qu'elle touche, +5° sur un buste. Risque de finir dans le vide.
- **Boule d'échange** : se lance ; le premier joueur touché échange sa place avec le lanceur. Pour apparaître
  à côté du buste adverse, ou envoyer un ennemi au bord du vide.
- **Cadeau piégé** : se pose et ressemble à une pile d'or. L'adversaire qui le ramasse déclenche une petite
  explosion (30 dégâts, forte projection, aucun effet sur le buste).
- **Bulle de gravité** : posée, crée une zone de 8 m en gravité basse pendant 15 s. Sauts géants pour
  passer les murs en pierre ou atteindre un buste emmuré.

Recommandation de Claude pour le lancement : bombe + boule de bowling (attaque), aimant (économie),
boule d'échange (déplacement), soit 4 objets rares tirés au hasard à chaque apparition.

### Questions encore ouvertes (GDD section 17)

- Bac à sable servant de tutoriel (buste d'entraînement, défis courts)
- Progression par expérience débloquant les skins (retirée du jalon M5 en GDD v1.1)
- Bouton « Revanche » en fin de partie
- Écran de fin avec titres humoristiques

## Idées validées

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

## Idées rejetées (ne pas reproposer)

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
- Noms déjà pris : Wobble Wars, Topple, Knockoff, Plinth, tout nom contenant « Bed »
