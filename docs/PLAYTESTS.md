# Sessions de test

Une entrée par session (voir `docs/QUALITY.md`, section 6). Chaque retour devient une tâche ou un bug dans
`docs/PROGRESS.md`.

## Modèle

### JJ/MM/AAAA : jalon, version testée
- **Joueurs** : qui, combien, sur quels PC.
- **Format** : solo, 1v1, 2v2, 3v3.
- **Ce qui était drôle** :
- **Ce qui frustrait** :
- **Sensations** (déplacements, lancers, coups) :
- **Bugs** :
- **Performances** (images/s, latence) :
- **Décisions** :

## Liste à vérifier : fin du M1 (scène `Arena_Greybox`)

À cocher manette en main (clavier et souris). F1 affiche les mesures en haut à gauche.

- [ ] Déplacements : départ et arrêt quasi immédiats, saut tolérant, escaliers, accroupi au bord (scène `Movement_Test`).
- [ ] Chute dans le vide : sifflement, fondu, retour au départ lisible et pas frustrant.
- [ ] Tremplin (devant la base bleue) : vol d'environ 2 s, arrivée lisible sur le disque vert.
- [ ] Ramasser (E) une caisse, une planche, une brique ; la barre « pulse » ; changer d'emplacement (1-5, molette).
- [ ] Lâcher (G) un exemplaire devant soi.
- [ ] **Critère 1** : lancer une caisse est satisfaisant (clic gauche rapide, clic droit maintenu = chargé).
- [ ] Main nue (emplacement vide + clic gauche) : le mannequin recule d'environ 2 m, « paf ».
- [ ] Caisse lancée chargée sur le mannequin : ragdoll 1,5 s, cri, il se relève.
- [ ] Buste orange : chaque caisse le fait pencher, la jauge suit, clignote au-dessus de 30°.
- [ ] S'appuyer sur le buste le redresse ; seul, il se redresse après 20 s sans coup.
- [ ] **Critère 2** : le faire tomber seul prend 1 à 2 minutes (chrono dans les mesures, du 1er coup à la chute). F6 le remet debout.
- [ ] **Critère 3** : F5 (50 caisses) ; les images/s restent au-dessus de 60, les caisses passent « en veille ».
- [ ] Console Unity : aucune erreur ni avertissement pendant toute la session.
- [ ] Alt-Tab, fenêtre, plein écran ; AZERTY et QWERTY ; spam des touches (E, G, clics).

## Sessions

### 14/12/2026 : fin du M1, `Arena_Greybox`
- **Joueurs** : Julien, seul, sur son PC.
- **Format** : solo.
- **Avis** : « c'est pas mal ». M1 validé par l'utilisateur (3 critères d'acceptation).
- **Mesures du CLI** : buste tombé en 19 caisses ; 111 objets physiques à 480-540 images/s dans l'éditeur, 110 en veille.
- **Décisions** : passage au M2 (réseau), FishNet + FishySteamworks, tests d'abord en local.
