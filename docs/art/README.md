# Aperçus de la direction artistique

Maquettes 3D faites avec des formes simples (three.js), pour juger du style avant Unity. Ce ne sont **pas**
les graphismes finaux : les modèles définitifs viendront de packs gratuits (Kenney, Quaternius, KayKit) et de
Blender, avec les mêmes couleurs et la même ambiance.

| Vue | Style A : low poly en aplats | Style B : cel-shading avec contours |
| --- | --- | --- |
| Vue d'ensemble | ![](wide_flat.png) | ![](wide_toon.png) |
| Attaque du buste orange (vue joueur) | ![](bust_flat.png) | ![](bust_toon.png) |
| Arrivée au centre | ![](center_flat.png) | ![](center_toon.png) |

Régénérer les images : `cd tools/style_preview && npm install`, servir le dossier (`python3 -m http.server`),
puis ouvrir `index.html?view=wide|bust|center&style=flat|toon` dans un navigateur.

## Version 2 : « le petit empire de Bustus » (à valider)

Retour de l'utilisateur : la première version manquait de caractère, surtout les bases ; les ponts plaisent.
Chaque base devient le petit empire vaniteux de son Bustus, même plan de jeu des deux côtés, décor
différent : marbre blanc et lapis pour le bleu, grès et terre cuite pour l'orange.

| Vue | Image |
| --- | --- |
| Vue d'ensemble | ![](empire_wide.png) |
| Arrivée dans la base bleue depuis le pont | ![](empire_base.png) |
| Attaque du buste orange | ![](empire_bust.png) |
| Centre (ancien forum en ruine) | ![](empire_center.png) |

Les images de la version 1 (`wide_*`, `bust_*`, `center_*`) ont été faites avec l'ancienne scène,
visible dans l'historique Git.

## Version 3 : la statue du père et le ciel des phases (GDD v1.15)

Au centre, la statue géante du père des jumeaux est tombée en morceaux : sa main ouverte tient l'objet rare,
sa tête est couchée dans l'herbe, un morceau de bras et un pan de toge traînent autour. Le ciel change
avec les phases de la partie (`index.html?phase=day|dusk|storm`, vue `father` pour le centre).

| Phase | Centre | Vue d'ensemble |
| --- | --- | --- |
| Début de partie | ![](phase_day_center.png) | ![](empire_wide.png) |
| Montée en tension (15 min) | ![](phase_dusk_center.png) | ![](phase_dusk_wide.png) |
| Mort subite (25 min) | ![](phase_storm_center.png) | ![](phase_storm_wide.png) |

## Version 4 : les personnages jouables (GDD v1.17)

Petits légionnaires : casque à plumet aux couleurs de l'équipe, tunique, cape, gros yeux. Sur l'image de
présentation, l'orange à la batte montre sa zone de touche (capsule bleue pour le corps, sphère jaune pour
la tête) : elle colle à la silhouette et ne dépend pas des éléments cosmétiques.

| Vue | Image |
| --- | --- |
| Présentation (maillet en préparation, batte, arc, accroupi avec une planche) | ![](players_lineup.png) |
| Attaque du buste orange | ![](players_attack.png) |
