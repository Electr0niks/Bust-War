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
| Pont central | X de −38 à −12, Z de −2 à +2 | 26 m de long, 4 m de large, sans garde-corps ; monte de 2 m sur ses 6 derniers mètres. C'est la seule route fixe |
| Île centrale | Centre (0, 0), Y = +2 | Rayon 12 m |
| Générateur central | (0, −4) | |
| Apparition des objets rares | (0, +4), sur un petit piédestal | |
| Tremplin de base | (−40, +12), à l'avant de la base | Propulse en cloche jusqu'à (−6, +6) sur l'île centrale, environ 2 s de vol ; indestructible, construction interdite à 3 m |
| Barrière de préparation | Cercle autour de l'île centrale | Mur invisible qui disparaît à la fin de la préparation ; tremplins désactivés et construction limitée à sa base pendant la préparation |

## Distances (réapparition bleue → buste orange, au sprint à 9 m/s)

| Trajet | Distance | Temps | Caractère |
| --- | --- | --- | --- |
| Tremplin puis pont | ~23 m + vol + ~63 m | ~12 s | Rapide, mais on arrive au centre visible et sans défense pendant le vol |
| À pied par le pont | ~110 m | ~12 s | La route normale, qui passe forcément par le centre disputé |
| Pont construit pour contourner le centre | Au choix | Selon le pont | Coûte de l'or (planches, plateformes) et peut être cassé par l'adversaire |

**Une seule route fixe**, par choix : avec 4 joueurs, plusieurs routes éparpilleraient les joueurs et les
rencontres deviendraient rares. Tout passe par le centre ; ceux qui veulent l'éviter construisent leur pont
dans le vide, ce qui met la construction (un pilier du jeu) au cœur des choix d'attaque.

## Décor solide (M6)

Les éléments ci-dessous arrêtent les joueurs et les tirs ; tout le reste du décor se traverse. Même disposition des
deux côtés (X en miroir). Construits par `Editor/DecorBuilder`.

| Élément | Position (côté orange) | Notes |
| --- | --- | --- |
| Porte du pont | X 39, piliers en Z ±2,9 | Passage de 4,7 m, linteau à 4,2 m |
| Colonnade | Z +5,7 (4 colonnes) et Z −5,7 (3, dont une cassée) | X 53,6 à 60,8 ; laisse la place de la cloche et du filet |
| Temple | Autour de (50, −9), rayon 3,3 | 6 colonnes fines, ouvert de tous les côtés |
| Auvent de la boutique | (50, +9), à 3 m de haut | Les poteaux se traversent |
| Ruines du centre | 8 colonnes, 2 tambours, au bord | Hors de la trajectoire des tremplins |
| Tête du père | (0, −9,1) | Escaladable : barbe, mâchoire, crâne (2,2 m au plus haut) |

## Pour le M1

- Monter tout ça en cubes et cylindres gris (ProBuilder ou primitives Unity).
- Les couleurs bleu et orange des bases suffisent comme repère visuel.
- Mesurer les temps de course réels une fois le contrôleur réglé, et ajuster les longueurs ici et dans le script.
