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
