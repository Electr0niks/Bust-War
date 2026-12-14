# CLAUDE.md : Bust Wars

## Le jeu en bref

Bust Wars est un party game multijoueur compétitif en première personne, pour PC (Steam, environ 5 €).
Deux équipes (2v2 standard, 1v1 et 3v3 possibles) ont chacune une base sur une île flottante.
Chaque base porte un buste géant posé sur un socle au bord du vide : il faut faire tomber celui d'en face.
Les joueurs récoltent de l'or, achètent armes, objets et défenses, et construisent partout sur la carte.
Une seule manche d'environ 30 minutes, du chaos physique, de la vraie visée, entre amis.

**Source de vérité : `docs/GDD.md`.** En cas de doute, suivre le GDD ; si une information manque,
poser la question au lieu d'inventer.

## Règles de travail (GDD, section 0)

- Avancer **jalon par jalon** (GDD section 13). Ne pas commencer un jalon tant que les critères du
  précédent ne sont pas validés par un humain.
- **Ne rien implémenter de la section 14 (hors périmètre)** sans demande explicite.
- Toutes les valeurs d'équilibrage (dégâts, prix, durées, angles…) vont dans **un seul fichier de
  configuration** (ScriptableObject ou JSON), jamais en dur dans le code. Valeurs de départ : section 15.
- Code simple et lisible : une responsabilité par script, noms explicites.
- Multijoueur dès la conception : toute logique de gameplay doit pouvoir tourner côté hôte
  (autorité serveur), même pendant les jalons solo.
- Commits fréquents : un commit par fonctionnalité qui marche.
- Les sensations se règlent à la main : exposer les paramètres dans l'inspecteur ou la config.

## Exigence de qualité

Petit jeu, mais **pas bâclé**. Une fonctionnalité n'est terminée que si elle respecte la définition de
« terminé » de `docs/QUALITY.md` : testée en jeu, retour visuel et sonore, aucune erreur ni avertissement,
performances tenues, cas limites essayés, tests `Core` au vert. Revue de code avant chaque fin de jalon.

## Conventions

- **Code, noms et commentaires : en anglais** (commentaires courts).
- **Documentation (`docs/`, ce fichier, messages à l'utilisateur) : en français.**
- **Textes du jeu** : jamais en dur dans le code, toujours une clé dans `Localization/fr.json` et `en.json`.
- Moteur : Unity 6, C#. Le projet Unity vit dans `unity/` (scripts prêts, projet à créer : `docs/INSTALL_UNITY.md`).
- Organisation du code conseillée (GDD section 12) : `Scripts/Player`, `Scripts/Inventory`,
  `Scripts/Combat`, `Scripts/Bust`, `Scripts/Economy`, `Scripts/Building`, `Scripts/Match`,
  `Scripts/Network`, `Scripts/UI`, `Config/`.

## Arborescence

- `docs/GDD.md` : document de conception (source de vérité).
- `docs/PROGRESS.md` : état du projet, jalon en cours, journal des sessions.
- `docs/BRAINSTORM.md` : idées à valider, validées, rejetées (ne jamais reproposer les rejetées).
- `docs/M1_PLAN.md`, `docs/MAP.md`, `docs/TECH.md` : plan du jalon M1, plan de la carte, choix techniques.
- `docs/QUALITY.md`, `docs/AUDIO_VFX.md`, `docs/UI.md`, `docs/PLAYTESTS.md` : qualité, sons et effets, interface, tests.
- `unity/` : projet Unity. `Assets/_Project/Scripts/Core/` contient les règles du jeu sans dépendance à Unity
  (pas de `UnityEngine` dans ce dossier) ; `Assets/_Project/Config/balance.json` est le fichier d'équilibrage.
- `tests/` : tests .NET des règles de `Core` (`cd tests && dotnet test`), à relancer à chaque modification.
- `tools/` : scripts et outils annexes. `python3 tools/balance_check.py` recalcule les chiffres clés
  d'équilibrage à partir de la section 15 du GDD : le relancer après chaque changement de valeurs.

## Déroulé de chaque session

1. Lire `docs/PROGRESS.md` (et le GDD si besoin).
2. Proposer un plan court pour la session.
3. **Attendre la validation** de l'utilisateur avant d'agir.
4. Implémenter.
5. Tester (`dotnet test`, puis en jeu) et vérifier la définition de « terminé » ; dire honnêtement ce qui
   n'a pas pu être testé.
6. Committer (un commit par fonctionnalité qui marche).
7. Mettre à jour `docs/PROGRESS.md` (état, prochaine tâche, décisions, bugs, journal) et committer.

## Brainstorming

- Toute nouvelle idée va dans `docs/BRAINSTORM.md`, section « Idées à valider ».
- Une idée validée par l'utilisateur passe dans « Idées validées » et doit être reportée dans le GDD.
- Ne jamais reproposer une idée de la section « Idées rejetées ».
