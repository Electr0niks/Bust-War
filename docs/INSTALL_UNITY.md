# Installer Unity et lancer le premier test

Guide pas à pas pour la préparation du jalon M1 (`docs/M1_PLAN.md`). Compte environ 1 h, surtout du téléchargement.
À la fin, tu te déplaces dans la scène de test avec les mêmes réglages que le terrain d'essai du navigateur.

## 1. Récupérer le dépôt

Si ce n'est pas déjà fait, installe Git (https://git-scm.com), puis dans un terminal :

```bash
git clone https://github.com/Electr0niks/Bust-War.git
```

Le dossier `Bust-War/unity/` contient déjà nos scripts (`Assets/_Project/`), mais pas encore de projet Unity complet.

## 2. Installer Unity

1. Télécharger et installer **Unity Hub** : https://unity.com/download
2. Se connecter (compte Unity gratuit, licence **Personal**).
3. Onglet **Installs** > **Install Editor** > choisir la dernière **Unity 6 LTS** (étiquette « LTS »).
4. Modules à cocher :
   - **Microsoft Visual Studio Community** (ou utiliser Rider / VS Code si tu préfères) ;
   - **Windows Build Support (IL2CPP)**.
5. Lancer l'installation (plusieurs Go).

## 3. Créer le projet

Unity Hub refuse de créer un projet dans un dossier qui n'est pas vide. On crée donc un projet à côté,
puis on recopie ses réglages dans `unity/`.

1. Unity Hub > **Projects** > **New project**.
2. Modèle **Universal 3D** (c'est l'URP). Nom : `BustWarsTemp`, emplacement : n'importe où **hors** du dépôt.
3. **Create project**. Attendre l'ouverture de l'éditeur, puis **le fermer**.
4. Dans l'explorateur, copier depuis `BustWarsTemp/` vers `Bust-War/unity/` :
   - les dossiers `Packages/` et `ProjectSettings/` en entier ;
   - **le contenu** de `BustWarsTemp/Assets/` dans `Bust-War/unity/Assets/` (à côté de `_Project/`, rien ne doit être écrasé).
5. Unity Hub > **Projects** > flèche de **Add** > **Add project from disk** > choisir `Bust-War/unity/`.
6. Ouvrir le projet. La première ouverture prend quelques minutes.
7. Tu peux supprimer `BustWarsTemp/`.

## 4. Vérifier les réglages

1. **Window > Package Manager** > **In Project** : vérifier que **Input System** est présent.
   Sinon : **Unity Registry** > Input System > **Install**.
2. **Edit > Project Settings > Player > Other Settings > Active Input Handling** : choisir
   **Input System Package (New)** ou **Both**. Si Unity demande de redémarrer, accepter.
3. **Console** (Window > General > Console) : **aucune erreur rouge**. S'il y en a, copie-les-moi telles quelles.

## 5. Créer la scène de test (automatique)

Dans la barre de menu de Unity : **Bust Wars > Create Movement Test Scene**.

L'outil construit tout seul :
- le parcours : escaliers de 0,5 m, mur de 2,5 m (infranchissable), caisses de 1 m et 1,5 m, tunnel bas
  (à passer accroupi), plateforme de 3 m pour tester le bord, trous de 4 m et 5,5 m, ligne droite avec repères tous les 10 m ;
- le joueur, câblé : `CharacterController`, `PlayerInputReader`, `PlayerMotor`, `PlayerLook`,
  puis `CameraRig` (`CameraFeel`) > `PitchPivot` > `Main Camera` ;
- l'objet `BalanceLoader`, relié à `Config/balance.json`.

La scène est enregistrée dans `Assets/_Project/Scenes/Movement_Test.unity`.

## 6. Jouer

Appuyer sur **Play** (▶). La console doit afficher « Balance loaded ».

| Touche | Action |
| --- | --- |
| Z Q S D (W A S D en QWERTY) | Se déplacer |
| Souris | Regarder |
| Espace | Sauter |
| Maj (gauche ou droite) | Sprinter |
| Ctrl ou C | S'accroupir (on ne tombe pas du bord) |
| Échap | Libérer la souris (un clic pour la reprendre) |

À vérifier, comme dans le terrain d'essai du navigateur :
- départ et arrêt quasi immédiats, mais souples ;
- sauter en sprintant passe le trou de 5,5 m, pas en marchant ;
- monter l'escalier sans sauter ; le mur de 2,5 m ne se franchit pas ;
- accroupi au bord de la plateforme : on ne tombe pas ; dans le tunnel : impossible de se relever ;
- caméra vivante mais discrète, aucun effet lourd.

**Régler les sensations** : modifier `Assets/_Project/Config/balance.json` (section `movement` et `feel`),
enregistrer, relancer Play. Les effets de caméra se règlent aussi en direct dans l'inspecteur de `CameraRig`
(curseurs « Comfort settings »), et la sensibilité de la souris sur `Player` > `PlayerLook`.

## 7. Committer

Une fois que tout marche :

```bash
git add -A
```

```bash
git commit -m "Unity project created, movement test scene"
```

```bash
git push
```

Les fichiers `.meta` doivent être committés (ils relient les objets entre eux). Les dossiers `Library/`, `Temp/`,
`Logs/` et `UserSettings/` sont ignorés automatiquement par le `.gitignore`.

## En cas de problème

- **« The type or namespace InputSystem could not be found »** : étape 4.1, installer Input System.
- **Le menu « Bust Wars » n'apparaît pas** : il y a une erreur de compilation dans la console ; la corriger d'abord.
- **Les objets sont roses** : le projet n'utilise pas l'URP. Recréer `BustWarsTemp` avec le modèle **Universal 3D**
  et recopier `Packages/` et `ProjectSettings/`, puis supprimer `Assets/_Project/Materials/` et relancer l'étape 5.
- **La souris ne tourne pas la vue** : cliquer dans la fenêtre Game pour la capturer.
