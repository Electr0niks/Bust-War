# Charte qualité de Bust Wars

Bust Wars est un petit party game, vendu environ 5 €. Ce n'est pas une raison pour livrer quelque chose de bâclé :
chaque fonctionnalité doit être **finie, réactive, lisible et solide**. La finition se fait **pendant** chaque
jalon, pas seulement au jalon M6.

## 1. Définition de « terminé »

Une fonctionnalité n'est terminée que si **tous** ces points sont vrais :

1. Elle marche en jeu et un humain l'a testée manette en main (clavier et souris).
2. Sa logique est dans `Core` quand c'est possible, couverte par des tests qui passent (`cd tests && dotnet test`).
3. Ses valeurs sont dans `balance.json`, aucune valeur d'équilibrage n'est en dur dans le code.
   Ses textes visibles sont dans les tables de traduction, en français **et** en anglais, jamais en dur dans le code.
4. Elle a un **retour visuel et sonore** : au minimum un son provisoire et un effet simple. Une action
   silencieuse ou sans effet à l'écran n'est pas finie.
5. La console Unity n'affiche **aucune erreur ni avertissement**.
6. À partir du M2 : elle marche chez l'hôte **et** chez un client, avec une latence simulée de 100 ms.
7. Les cas limites ont été essayés (voir section 5) : rien ne plante, rien ne reste bloqué.
8. Elle respecte les budgets de performance (section 3).
9. Elle est notée dans `docs/PROGRESS.md` et committée seule.

## 2. Sensations de jeu (« game feel »)

Ce qui fait qu'un jeu paraît soigné, à prévoir dès le M1 et pas seulement en finition :

- **Réactivité** : une touche produit son effet à l'image suivante. Les déplacements suivent les règles
  de la section 4 du GDD (accélération quasi immédiate, contrôle en l'air, saut tolérant).
- **Impact** : chaque coup qui touche a un micro-arrêt de 40 à 80 ms (« hit-stop ») sur les coups lourds,
  un petit tremblement d'écran (réglable, désactivable), des particules et un son.
- **Anticipation** : les armes lentes (maillet) ont une courte prise d'élan visible, pour que l'adversaire
  puisse réagir.
- **Sons** : chaque son a plusieurs variantes ou une légère variation de hauteur, pour ne jamais sonner
  répétitif. Le volume des sons dépend de la distance.
- **Lisibilité** : on reconnaît d'un coup d'œil l'équipe (bleu ou orange), l'arme en main d'un adversaire,
  l'état de son buste (jauge et expression de Bustus) et ce qui est cassable.
- **Interface** : chaque clic donne un retour immédiat (son, animation courte). Un bouton grisé dit
  pourquoi (« Pas assez d'or », « Inventaire plein »).
- **Transitions** : pas de coupure sèche entre menu, lobby, partie et résultats ; des fondus courts.

## 3. Budgets de performance

| Mesure | Objectif |
| --- | --- |
| Images par seconde, PC modeste (carte graphique de type GTX 1060, 8 Go de RAM, 1080p) | 60 minimum, en pleine partie à 6 joueurs |
| Images par seconde, PC moyen | 120 ou plus |
| Objets physiques actifs | 150 au maximum (GDD section 12), mise en veille des objets immobiles |
| Temps de chargement d'une partie | Moins de 10 s |
| Latence jouable | 100 ms sans gêne, 150 ms encore jouable |
| Allocations mémoire par image en jeu | Aucune dans les scripts appelés à chaque image |

Mesure : profileur Unity à la fin de chaque jalon, sur la scène la plus chargée. `tools/perf.ps1` la joue tout seul
dans le build de développement : hôte en 1920 × 1080, 5 autres joueurs sans affichage, 300 pièces, 50 caisses, les trois
qualités, puis chaque effet coupé à son tour. Le résultat s'affiche à la fin (environ 2 min).

## 4. Qualité du code

- Une responsabilité par script, noms explicites, commentaires courts (GDD section 0).
- Les règles dans `Core` (sans Unity, testées), l'affichage et la physique dans la couche Unity.
- Pas de recherche d'objets coûteuse dans les boucles (`FindObjectOfType`, `GetComponent` à chaque image) :
  références mises en cache.
- Pas de chaîne de caractères ni de liste créée à chaque image dans les scripts chauds.
- Revue de code avant chaque validation de jalon (commande `/code-review`), corrections faites avant de passer
  au jalon suivant.
- Tests lancés automatiquement sur GitHub à chaque envoi (`.github/workflows/tests.yml`) : un envoi qui casse
  un test se corrige tout de suite.

## 5. Robustesse : cas limites à essayer

- Alt-Tab, changement de résolution, plein écran et fenêtré.
- Clavier AZERTY et QWERTY, touches remappées.
- Spam de touches (clic très rapide, ramasser et lâcher en boucle).
- Joueur qui meurt pendant un ragdoll, une pose, un achat ou un vol de tremplin.
- Inventaire plein, or à 0, pile à 99.
- À partir du M2 : client qui se déconnecte en pleine partie (la partie continue, GDD section 2),
  **hôte qui quitte** (retour propre au menu avec un message clair pour tout le monde), perte de paquets.

## 6. Sessions de test (playtests)

À la fin de chaque jalon, et dès que possible avec de vrais amis à partir du M2 :

1. Jouer avec une liste de choses à vérifier (critères du jalon dans le GDD section 13).
2. Noter dans `docs/PLAYTESTS.md` : date, joueurs, ce qui était drôle, ce qui frustrait, les bugs.
3. Transformer chaque retour en tâche ou en bug dans `docs/PROGRESS.md`.
4. Un jalon n'est validé que si la session de test est concluante (GDD section 0 : validation humaine).

## 7. Accessibilité et confort (prévus dès la conception)

- Touches remappables, sensibilité de la souris, champ de vision réglable.
- Réduction des effets de caméra (tremblements, ragdoll), comme prévu par le GDD.
- Bleu et orange restent distinguables pour la plupart des formes de daltonisme ; les équipes ont aussi un
  signe distinctif autre que la couleur (forme des lauriers de Bustus, icônes).
- Textes lisibles en 1080p comme sur un écran 1440p.
