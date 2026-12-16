# Retours visuels et sonores

Chaque action du jeu a un retour visuel **et** sonore (définition de « terminé », `docs/QUALITY.md`).
Ce tableau est la liste de référence : une ligne sans son ni effet en jeu est une fonctionnalité non finie.
Au début, sons et effets sont provisoires ; ils sont remplacés par les versions finales au M6.

Règles générales :
- Chaque son a 2 à 4 variantes, ou une variation de hauteur aléatoire (`feel.soundPitchVariation`).
- Les sons du monde sont spatialisés (on entend d'où vient le danger) ; ceux de l'interface ne le sont pas.
- Les effets aux couleurs d'une équipe (traînées, éclats) prennent sa couleur, bleu ou orange.
- Tremblements d'écran et ralentis respectent l'option « réduire les effets de caméra ».

## Joueur et déplacements

| Événement | Visuel | Son | Jalon |
| --- | --- | --- | --- |
| Pas (marche, sprint) | Petite poussière | Pas légers, plus rapides au sprint, selon la surface (pierre, bois) | M1 |
| Saut / atterrissage | Petite poussière à l'atterrissage | « Hop » léger / bruit mat selon la hauteur | M1 |
| Tremplin | Traînée de vent derrière le joueur, champ de vision qui s'élargit | « Boing » puis souffle de vent | M1 |
| Ramasser | L'objet vole vers la caméra et rétrécit, l'emplacement de la barre « pulse » | Petit « pop » | M1 |
| Lâcher (G) | L'objet apparaît devant soi | « Plop » discret | M1 |
| Ragdoll | Corps qui part en vrille | Cri cartoon exagéré | M1 |
| Chute dans le vide | Le joueur rapetisse, nuage en bas | Sifflement descendant et cri qui s'éloigne | M1 |
| Dégâts reçus | Bords de l'écran rouges, brièvement | « Ouf » du personnage | M3 |
| Mort par les coups | Le corps s'effondre, les objets tombent en éventail | Son de chute et « ding » de l'inventaire qui tombe | M3 |
| Réapparition | Petit nuage, scintillement pendant l'invulnérabilité | « Pop » | M3 |

## Lancers et armes

| Événement | Visuel | Son | Jalon |
| --- | --- | --- | --- |
| Charge d'un lancer (clic droit) | Bras qui recule, anneau de charge autour du viseur | Tension qui monte | M1 |
| Lancer, pose d'une pièce | Geste des bras (vu par tous), traînée derrière l'objet | « Whoosh » plus fort selon la charge | M1 |
| Impact caisse / brique | Éclats, poussière | Choc bois / choc pierre | M1 |
| Main nue qui touche | Les poings frappent l'un après l'autre ; petite étoile et étincelles au point d'impact | « Paf » | M1 |
| Batte | Prise d'élan courte, balayage avec traînée de l'arme, étoile jaune à l'impact | « Swing » puis « Bonk » | M3 |
| Maillet | Prise d'élan visible (pour que l'adversaire réagisse), onde au sol, fumée et grande étoile à l'impact, micro-arrêt | Grincement d'élan puis gros « BOUM » | M3 |
| Pioche | Étincelles sur la pierre, copeaux sur le bois | « Tchac » métallique | M3 |
| Arc | Corde tendue, flèche qui vibre à pleine charge | Grincement de corde, « tchouf » au tir, impact sourd | M3 |
| Bombe | Mèche qui crépite, clignotement qui accélère, explosion cartoon : étoile, volutes, onde qui s'arrête au rayon des dégâts | Tic-tac qui accélère, explosion | M3 |
| Boule de bowling | Traînée de poussière au sol | Roulement grave, « strike » quand elle renverse des joueurs | M3 |
| Aimant | Ondes qui convergent vers le porteur | Bourdonnement électrique, cliquetis des objets attirés | M3 |
| Boule d'échange | Deux éclairs aux deux positions | « Zwip » | M3 |

## Buste (Bustus)

| Événement | Visuel | Son | Jalon |
| --- | --- | --- | --- |
| Coup reçu | Grimace, léger tremblement, éclats de marbre | « Bonk » et grognement | M1 (son provisoire), M6 (voix) |
| Inclinaison (paliers) | Expression : hautain, inquiet, paniqué, terrifié | Marmonnements, gémissements, cri d'alarme à 30° | M6 |
| Redressé | Soupir visible | Soupir de soulagement | M6 |
| Adversaire sur son socle | Alerte en haut de l'écran pour l'équipe concernée | Petite alarme | M3 |
| Filet de sécurité | Le filet se tend et renvoie le buste | « Boing » grave, rire nerveux de Bustus | M4 |
| Chute | Ralenti de 3 s, gros morceaux, poussière | Long cri, fracas, jingle de victoire / défaite | M1 (sans ralenti), M5 (ralenti) |

## Décor vivant (sans effet sur le jeu)

| Événement | Visuel | Son | Jalon |
| --- | --- | --- | --- |
| Vol d'oiseaux qui passe | Deux vols de 7 en V | Cris lointains | M6 |
| Oiseau posé | Picore et tourne la tête ; s'envole quand on approche | Pépiement ; battement d'ailes | M6 |
| Fontaine | Deux jets, anneaux sur l'eau | Filet d'eau, de près seulement | M6 |
| Torches | S'allument une à une au coucher, halo | Petit souffle de feu | M6 |
| Éclair | Dessiné au loin avec ses branches | Tonnerre 0,4 à 1,8 s plus tard | M6 |
| Pluie | Gouttes et éclaboussures, sec sous les toits | Pluie en boucle | M6 |
| Bustus s'ennuie | Cligne, bâille, suit un oiseau des yeux | Bâillement | M6 |

Tous ces sons sont faits par le code (`SfxBank`, `BustusVoice`, `ProceduralSfx.WaterLoop`).

## Économie et boutique

| Événement | Visuel | Son | Jalon |
| --- | --- | --- | --- |
| Pièce qui sort d'un générateur | Pièce qui jaillit et rebondit, brille | « Cling » | M3 |
| Ramasser de l'or | Compteur d'or qui grossit un instant | « Cling » dont la hauteur monte si on enchaîne vite | M3 |
| Achat réussi | L'objet apparaît dans la barre avec un rebond | Caisse enregistreuse | M3 |
| Achat refusé | Bouton qui tremble, raison affichée | « Bzz » court | M3 |
| Objet rare apparu | Annonce à l'écran, rayon de lumière sur le piédestal | Fanfare courte | M3 |

## Construction

| Événement | Visuel | Son | Jalon |
| --- | --- | --- | --- |
| Aperçu de pose | Fantôme transparent vert (possible) ou rouge (impossible) avec la raison | — | M4 |
| Pose | La pièce « tombe » en place avec un léger écrasement | Choc bois / pierre | M4 |
| Pièce touchée | Fissures qui s'élargissent selon les PV restants | Craquement | M4 |
| Pièce détruite | Morceaux physiques puis disparition rapide | Fracas | M4 |
| Trampoline, sol glissant, ventilateur | Ressort qui s'écrase, reflet brillant, souffle visible | « Boing », couinement, souffle | M4 |
| Cloche de verre touchée / brisée | Fêlures, puis éclats | « Tink », puis bris de verre | M4 |

## Partie et interface

| Événement | Visuel | Son | Jalon |
| --- | --- | --- | --- |
| Fin de la préparation | Barrière qui se dissout, compte à rebours 3-2-1 | Gong | M5 |
| Montée en tension | Bandeau à l'écran, ciel qui se colore | La musique ajoute une couche | M5 |
| Mort subite | Bandeau, fissures sur les socles | Alarme, musique plus intense | M5 |
| Résultats | Titres qui apparaissent un par un | Petits jingles comiques | M5 |
| Clic dans un menu | Bouton qui s'enfonce | « Clic » | M5 |

## Musique

Une musique de menu et une musique de partie **en couches** : légère au milieu de partie, une couche de plus
en montée en tension, une autre en mort subite. Courte boucle de victoire et de défaite.

Fait au M6 : marche antique un peu pompeuse en ré mineur, 112 à la noire, écrite et produite par `tools/music.py`
(le relancer après avoir changé une note ; il vérifie la durée des mélodies et leur accord avec l'harmonie). Les trois
couches de partie font 32 mesures chacune (68,6 s) et tournent toujours ensemble ; seul leur volume change.

## Sources

M6 : 27 sons viennent des packs Kenney (CC0) Impact Sounds, Interface Sounds et Music Jingles, rangés dans
`Assets/_Project/Audio/Resources/Sfx/<Nom>/` (plusieurs variantes jouées au hasard, ramenées en mono et au niveau des
sons d'avant ; licence dans `Audio/LICENSE_Kenney.txt`). Les sons sans équivalent dans ces packs (explosion, chute du
buste, gong, cor, alarme, cri, arc, aimant…) restent générés par le code en attendant mieux.
Les 9 voix de Bustus sont aussi faites par le code (`Audio/BustusVoice` : un bourdonnement filtré en voyelles).
Sons provisoires d'origine : packs audio de Kenney (CC0). Sons finaux : banques libres (licence à vérifier une par une,
fichier de licence gardé à côté) ou enregistrements maison. Pas de sons générés par IA (déclaration Steam).
