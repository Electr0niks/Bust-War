# Interface et écrans

Principe : peu d'éléments à l'écran, lisibles d'un coup d'œil pendant le chaos. Tout ce qui est propre à une
équipe porte sa couleur (bleu ou orange). Chaque clic a un retour immédiat (`docs/QUALITY.md`).

## Écran de jeu (HUD)

![Maquette de l'écran de jeu](hud_mockup.svg)

Maquette générée par `python3 tools/hud_svg.py`.

| Zone | Élément | Détail |
| --- | --- | --- |
| Haut, centre | Jauges des deux bustes | Jauge bleue à gauche, orange à droite, avec le visage de Bustus (expression selon l'inclinaison). La jauge clignote au-dessus de 30°. Petite icône si le socle est renforcé, la cloche ou le filet en place |
| Haut, centre (sous les jauges) | Chrono et phase | « Préparation 1:42 », puis temps écoulé ; bandeau à chaque changement de phase |
| Haut, centre (alertes) | Alertes | « Un adversaire touche ton socle ! », « Objet rare au centre : aimant » |
| Haut, droite | Fil des événements | « Léa a envoyé Tom dans le vide », trois lignes au maximum, disparaissent vite |
| Centre | Viseur | Point simple ; anneau de charge autour pendant un lancer ou un tir d'arc ; petit signe quand un coup touche |
| Centre (sous le viseur) | Message de pose | En mode construction : « Trop près d'une réapparition », « Limite de 150 pièces atteinte »… |
| Bas, gauche | PV | Barre de vie, chiffres ; effet sur les bords de l'écran quand on prend des coups |
| Bas, centre | Barre d'inventaire | 5 emplacements numérotés 1 à 5, icône de l'objet et quantité, puis à part l'emplacement 6 réservé à l'or (pièce en filigrane quand il est vide) ; l'emplacement actif est agrandi et surligné |
| Plein écran | Réapparition | Fondu, compte à rebours « Retour dans 5 », vue de sa base |

## Style

Panneaux bleu nuit arrondis, boutons épais, or pour l'action principale, bleu-gris pour le reste, rouge pour quitter une
partie. Police Lilita One. Tout passe par `UiStyle` et `UiFactory` : aucune couleur ni forme propre à un écran. Un écran avec
des boutons se crée avec `CreateCanvas(..., clickable: true)`, sinon la souris ne les atteint pas.

## Boutique

S'ouvre en interagissant (E) avec le comptoir de sa base ; on reste vulnérable pendant l'achat.

- Onglets : Armes, Objets, Défenses, Équipe.
- Chaque article : icône, nom, prix, courte description (une ligne).
- Article trop cher ou inventaire plein : bouton grisé **avec la raison** (« Il manque 7 or », « Inventaire plein »).
- Achat d'équipe (générateur amélioré, socle renforcé) : indique s'il est déjà acheté.
- Raccourcis : chiffres pour les onglets, Échap pour fermer.

## Autres écrans

| Écran | Contenu |
| --- | --- |
| Menu principal | Jouer (créer un lobby), Entraînement, Réglages, Quitter. Les deux Bustus face à face en fond |
| Lobby | Deux colonnes bleu / orange avec les avatars Steam, choix du format (1v1, 2v2, 3v3) par l'hôte, bouton « Inviter des amis » (liste des amis connectés, dans le jeu ; aussi dans le menu pause pendant une partie ; l'ami invité voit « Rejoindre » sur son menu), changer d'équipe, bouton « Prêt », l'hôte lance quand tout le monde est prêt |
| Pause (Échap) | Reprendre, Réglages, Quitter la partie. Le jeu continue derrière (partie en ligne) |
| Réglages | Sensibilité, champ de vision, touches, volume (général, effets, musique, voix de Bustus), réduction des effets de caméra, qualité graphique, plein écran / fenêtré |
| Résultats | Ralenti de la chute, équipe gagnante, puis les titres un par un, puis Revanche / Revanche équipes mélangées / Retour au lobby (choix de l'hôte) |
| Hôte parti | Message clair « L'hôte a quitté la partie » et retour au menu |

## Langues

Français et anglais au lancement (GDD section 2). Langue par défaut : celle du client Steam si c'est l'une des
deux, sinon l'anglais ; modifiable dans les réglages.

- Les textes sont dans `unity/Assets/_Project/Localization/fr.json` et `en.json` (une clé, un texte).
- Le code n'écrit jamais un texte visible : il demande une clé à `LocalizationTable`
  (par exemple `shop.missingGold` → « Il manque {0} or » / « {0} gold short »).
- Les tests vérifient que les deux langues ont les mêmes clés et les mêmes `{0}`, et qu'aucun message prévu
  par le code (résultats de pose, titres, phases, objets) n'est sans texte.
- Prévoir des textes anglais souvent plus courts et des textes français plus longs : les boutons doivent
  tenir les deux.
