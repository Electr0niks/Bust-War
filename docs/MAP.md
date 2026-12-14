# Carte : plan de l'arène grise (jalon M1)

Première proposition de cotes, déduite du GDD (section 10). Tout se règle en test : ce plan sert à monter
l'arène grise en cubes, pas à figer la carte finale.

![Vue de dessus](map_topdown.svg)

Le schéma est généré par `python3 tools/map_svg.py` : modifier les cotes dans le script, pas dans le SVG.

## Repère

- Mètres. **X** va de la base bleue (ouest, X négatif) à la base orange (est, X positif). **Z** pointe au nord.
  **Y** est la hauteur. Ce sont les axes de Unity (X à droite, Z vers l'avant, Y vers le haut).
- La carte est symétrique par rapport à X = 0 : la base orange est le miroir de la base bleue.
- Sol des îles à Y = 0, île centrale à Y = +2. Sol de mort (chute dans le vide) à Y = −30.
- Construction : hauteur maximale Y = 12.

## Éléments

| Élément | Position (base bleue ; miroir en X pour l'orange) | Taille |
| --- | --- | --- |
| Île de base | X de −62 à −38, Z de −15 à +15 | 24 × 30 m |
| Buste sur son socle | (−58, 0), à 2,5 m du bord arrière (le vide) | Socle 3 m de diamètre, 1 m de haut ; buste 4 m |
| Réapparition | (−50, −9) | Construction interdite à 3 m |
| Boutique | (−50, +9) | Construction interdite à 3 m |
| Générateur de base | (−44, 0), à l'avant de la base | Exposé exprès : l'aimant adverse peut voler l'or |
| Pont central | X de −38 à −12, Z de −1,5 à +1,5 | 26 m de long, 3 m de large, sans garde-corps ; monte de 2 m sur ses 6 derniers mètres |
| Île centrale | Centre (0, 0), Y = +2 | Rayon 12 m |
| Générateur central | (0, −4) | |
| Apparition des objets rares | (0, +4), sur un petit piédestal | |
| Passage nord | De (−44, +15) à (−44, +28), puis jusqu'à (+44, +28), puis jusqu'à (+44, +15) | 5 m de large, garde-corps de 1 m des deux côtés |
| Plateformes sud | Ligne Z = −20, de X = −36 à +36, plus une marche de raccord depuis chaque base | 17 plateformes de 2,5 × 2,5 m, écarts de 2 m, hauteurs alternées (−0,5 / 0 / +0,5 m) |
| Passerelle nord-centre | X de −1,5 à +1,5, Z de +11,5 à +25,5 | 14 m de long, 3 m de large : relie le passage nord au centre |
| Raccord sud-centre | Une plateforme en (0, −15,5), entre la ligne sud et l'île centrale | 2,5 × 2,5 m |
| Tremplin de base | (−40, +12), à l'avant de la base | Propulse en cloche jusqu'à (−6, +6) sur l'île centrale, environ 2 s de vol ; indestructible, construction interdite à 3 m |
| Barrière de préparation | Cercle autour de l'île centrale, plus les deux bouts du passage nord et des plateformes sud | Mur invisible qui disparaît à la fin de la préparation ; les tremplins sont désactivés pendant la préparation |

## Distances (réapparition bleue → buste orange, au sprint à 9 m/s)

| Chemin | Distance | Temps | Caractère |
| --- | --- | --- | --- |
| Tremplin puis pont | ~23 m + vol + ~63 m | ~12 s | Le plus rapide, mais on arrive au centre visible et sans défense pendant le vol |
| Pont central | ~110 m | ~12 s | Le plus direct à pied, mais étroit, exposé, et passe par le centre disputé |
| Plateformes sud | ~118 m | ~13 s | Presque aussi rapide, évite le centre, mais une chute = mort |
| Passage nord | ~142 m | ~16 s | Le plus long, mais protégé par les garde-corps |

Les trois chemins sont reliés au centre (passerelle nord, raccord sud) : on peut changer de route en cours
de trajet, contourner un adversaire ou fuir. Avec les constructions des joueurs, il y a bien plus de
trois façons d'attaquer, sans éparpiller les 4 joueurs au point qu'ils ne se croisent plus.

Le saut de 1,2 m au sprint couvre environ 9 m à l'horizontale : les écarts de 2 m des plateformes sud
se franchissent sans difficulté, ce sont les coups et les explosions qui y sont dangereux.

**Écart avec le GDD** : le GDD décrit les plateformes sud comme « les plus rapides ». Le pont étant la ligne
droite entre les bases, les plateformes ne peuvent pas être plus courtes. Elles restent le chemin le plus rapide
*quand le centre est disputé*, puisqu'elles l'évitent. La formulation de la section 10 du GDD a été ajustée.

## Pour le M1

- Monter tout ça en cubes et cylindres gris (ProBuilder ou primitives Unity).
- Les couleurs bleu et orange des bases suffisent comme repère visuel.
- Mesurer les temps de course réels une fois le contrôleur réglé, et ajuster les longueurs ici et dans le script.
