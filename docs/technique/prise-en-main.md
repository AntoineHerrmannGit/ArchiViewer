# Prise en main pour un nouveau développeur

Cette page est le point de départ si vous découvrez le code d’ArchiViewer. Elle dit quoi installer, dans quel ordre
lire la documentation et le code, comment faire ses premières modifications et quelles règles respecter. Les termes
du projet sont définis dans le [glossaire](glossaire.md).

## 1. Installer et lancer

Prérequis : Windows (l’application est en WPF) et le SDK .NET 10.

```powershell
dotnet build .\ArchiViewer.slnx                       # compile tout ; un avertissement est une erreur
dotnet test  .\ArchiViewer.slnx                       # ≈ 769 tests, une vingtaine de secondes
dotnet run   --project .\src\GUI\ArchiViewer.App      # lance l’application
```

Dans l’application, ouvrez `Demo-Plateforme-Reservation.json` (à la racine du dépôt) avec **Fichier › Ouvrir…**,
déplacez quelques formes, puis cliquez sur **Optimiser le diagramme**. Vous venez de parcourir les deux flux les plus
importants du code.

## 2. Lire dans cet ordre

| Étape | Page | Ce que vous y apprenez |
|---|---|---|
| 1 | [Guide d’utilisation](../utilisateur/guide.md) | ce que fait l’application, vue de l’utilisateur |
| 2 | [Architecture technique](architecture.md) | les projets, qui dépend de qui, l’injection, le MVVM, les conventions |
| 3 | [Flux principaux](flux.md) | les quatre parcours de bout en bout, avec les fichiers à ouvrir |
| 4 | [Édition et historique](edition-historique.md) | le modèle, `DiagramEditor`, l’historique, les onglets |
| 5 | [Tests et compilation](tests-build.md) | écrire et lancer un test, les faux services |
| ensuite | selon votre sujet | [Géométrie](geometrie-rendu.md), [Moteur physique](mise-en-page-physique.md), [Arbre](mise-en-page-arbre.md), [Fichiers](fichiers-parametres.md), [Analyse](analyse-solutions.md) |

## 3. La solution en cinq minutes

- **Domain** : les données (`DiagramDocument`, `DiagramNode`, `DiagramEdge`). Aucune logique compliquée, aucune
  dépendance.
- **Core** : la logique, sans interface graphique.
  - `Geometry` calcule les contours et les tracés des liens ;
  - `Editing` contient `DiagramEditor`, **le seul objet qui modifie un diagramme** ;
  - `Layout`, `Layout.Physics` et `Layout.Layered` contiennent les optimiseurs ;
  - `ShapeLibrary` contient les bibliothèques de formes.
- **Services** : fichiers (JSON, exports, imports), paramètres, écriture atomique.
- **Analysis** : transformer une solution .NET en diagramme.
- **GUI** :
  - `Presentation` contient les ViewModels, **sans WPF** (testables) ;
  - `UI.Views` et `UI.Controls` contiennent le XAML ;
  - `App` assemble le tout.

Une règle explique presque toute l’architecture : **ce qui peut être testé sans fenêtre ne dépend pas de WPF.**

## 4. Où trouver quoi

| Je cherche… | Je regarde… |
|---|---|
| un type dont je connais le nom | le fichier du même nom : un fichier = un type |
| ce que fait un bouton | le XAML de la vue → la commande liée → le ViewModel (`Presentation`) |
| comment une modification est enregistrée | `Editing/DiagramEditor.*.cs`, partielle du thème (`.Nodes`, `.Edges`…) |
| pourquoi un lien est tracé ainsi | `Geometry/Edges` : le routeur, puis l’arrangement (`EdgeEndSpreading.Arrange`) |
| pourquoi l’optimiseur a fait ce choix | `Layout.Physics/PhysicsLayoutEngine.cs`, puis `Search/StartSearch.cs` |
| le format du fichier | `Persistence/Json`, `Persistence/Validation`, [Fichiers et paramètres](fichiers-parametres.md) |
| l’enregistrement des services | la méthode `AddArchiViewerXxx()` du projet (`…ServiceCollectionExtensions.cs`) |
| un exemple de test | le dossier de `tests/ArchiViewer.Tests` qui porte le nom du projet |

## 5. Premières modifications, pas à pas

### Ajouter un format d’export

1. Créer une classe qui implémente `IDiagramExporter` dans `Persistence/Export` (un fichier, un type).
2. L’enregistrer dans `AddArchiViewerPersistence()` avec `TryAddEnumerable`.
3. Écrire un test dans `tests/ArchiViewer.Tests/Persistence` qui exporte un petit diagramme et vérifie le texte.

Aucune autre classe n’est modifiée : le menu Fichier › Exporter lit le catalogue.

### Ajouter une propriété à une forme

C’est un **changement de format**, plus délicat :

1. ajouter la propriété à `DiagramNode` (Domain). `Clone()` copie les propriétés simples tout seul
   (`MemberwiseClone`) ; une liste ou un tableau doit être copié à la main. Le JSON la prend en compte tout seul et
   l’exige dans chaque fichier (`JsonDiagramSerializer` : toute propriété est obligatoire, toute inconnue refusée) ;
2. vérifier ses valeurs dans `DiagramValidator` ;
3. réécrire `Demo-Plateforme-Reservation.json` : le test d’aller-retour exige un JSON identique ;
4. ajouter la méthode de modification dans `DiagramEditor.Nodes.cs` (une entrée d’historique) ;
5. l’exposer dans le panneau des propriétés (`Presentation/Properties`) puis dans la vue ;
6. adapter les tests, et vérifier les messages visibles au texte exact ;
7. les exports GraphML et CSV échangent les propriétés par réflexion (`Persistence/Interchange`) : vérifier qu’elle y
   apparaît comme voulu.

Le format est unique et strict : il n’y a ni numéro de version ni conversion d’anciens fichiers. Les fichiers
existants doivent être convertis une fois.

### Ajouter un type de forme

Exemple : une étoile. Le plus souvent, une seule classe de géométrie suffit :

1. ajouter `Star` à `DiagramShapeKind` (les fichiers existants restent valides) ;
2. écrire `StarOutline`, dérivée de `ProportionalOutline`, qui ne donne que son tracé (modèle : `HexagonOutline`) ;
3. l’associer dans `ShapeOutlines.For` ;
4. ajouter sa tuile à `BasicShapesLibrary` et sa vignette 24 × 24 à `ShapeIcons`, son libellé à `Labels.Shapes`, sa
   correspondance DOT si Graphviz en a une.

Les tests génériques (`ShapeOutlineTests`, `ProportionalOutlineTests`, `BasicShapesLibraryTests`,
`AllShapesInterchangeTests`) parcourent tous les types : ils signalent tout oubli. Le détail est dans
[Géométrie](geometrie-rendu.md#ajouter-un-type-de-forme).

### Toucher à l’optimiseur ou au tracé des liens

1. Lire la page du moteur concerné en entier, en particulier « Lire le code dans l’ordre ».
2. Garder le **déterminisme** : pas d’heure, pas de `System.Random`, pas de dépendance à l’ordre des fils.
3. Mesurer avant et après : croisements, liens sous une forme, durée (voir
   [Vérifier qu’une optimisation ne change rien](tests-build.md#vérifier-quune-optimisation-de-performance-ne-change-rien)).

## 6. Règles à respecter

- **Français partout** : code, commentaires, interface, messages de commit. Typographie française : ’ « » →.
- **Un fichier, un type** ; les grandes classes sont découpées en partielles `Type.Theme.cs`.
- **MVVM sans générateurs de source** : `SetProperty` écrit à la main, commandes créées dans le constructeur.
- **Toute modification passe par `DiagramEditor`** ; une action de l’utilisateur = une entrée d’historique.
- **Traitement long** : par `DiagramViewModel.RunExclusiveAsync`, sur une copie du document.
- **Compiler et lancer les tests** avant chaque commit ; petits commits.
- **Messages visibles** (barre d’état, dialogues) vérifiés par un test au texte exact.

## 7. Pièges connus

- **Fins de ligne** : beaucoup de sources sont en CRLF ; un outil qui suppose des LF peut échouer sans le dire.
- **Nom ambigu `Geometry`** dans les vues WPF : écrire `System.Windows.Media.Geometry` pour le type WPF.
- **Hauteur des textes** : l’application la mesure avec WPF, les tests l’estiment. Un résultat d’optimisation peut donc
  différer légèrement entre les tests et l’application.
- **Paramètres utilisateur** : `%AppData%\ArchiViewer\settings.json`. Le sauvegarder avant de le modifier pour un essai,
  et le restaurer ensuite.
- **Diagnostics du moteur physique** : définir `ARCHIVIEWER_LAYOUT_SVG` pour obtenir des images SVG avant et après
  (voir [Moteur physique](mise-en-page-physique.md#tester-et-régler)).
