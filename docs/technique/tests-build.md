# Tests et compilation

## Prérequis

- Windows, car l’application est en WPF.
- SDK .NET 10.

## Commandes

```powershell
dotnet build .\ArchiViewer.slnx                    # toute la solution (les avertissements sont des erreurs)
dotnet test  .\ArchiViewer.slnx                    # tous les tests (≈ 626, une quinzaine de secondes)
dotnet test  .\ArchiViewer.slnx --filter "FullyQualifiedName~DocumentTabs"   # un sous-ensemble
dotnet run   --project .\src\GUI\ArchiViewer.App  # lancer l’application
```

La configuration commune est centralisée :

- `Directory.Build.props` : cible, `Nullable`, `TreatWarningsAsErrors`… ;
- `Directory.Packages.props` : versions des paquets NuGet.

Ces versions ne s’écrivent pas dans les `.csproj`.

## Organisation des tests

Il n’y a qu’un seul projet : `tests/ArchiViewer.Tests` (xUnit). Ses dossiers suivent les projets testés :

| Dossier | Sujet |
|---|---|
| `Domain/` | modèle, couleurs, palette |
| `Geometry/` | contours, points de connexion, tracés, Bézier |
| `Editing/` | `DiagramEditor` (invariants, groupes, liens, fusion), historique, plans |
| `Layout/` | catalogue des moteurs, moteur physique (dont longs déplacements, dégagement final, libellés), arbre de dépendances, diagnostics (désactivés par défaut) |
| `Dependencies/` | diagrammes de dépendances : règles (cycles), présentation, choix du moteur conseillé |
| `ShapeLibrary/` | bibliothèques de formes, recherche des modèles |
| `Analysis/` | lecture des solutions et des projets, diagramme de dépendances |
| `Persistence/` | sérialisation, format strict, validation, exports |
| `Settings/` | lecture et écriture des paramètres, valeurs invalides |
| `Storage/` | écriture atomique |
| `Presentation/` | ViewModels : coquille, onglets, canevas et gestes, propriétés, optimisation |
| `Support/` | `PresentationFixture`, `EditorFixture`, `TestServices`, faux services (un par fichier : `FakeDialogService`, `FakeLayoutEngine`, `GatedLayoutEngine`…) |

## Tester un ViewModel

`PresentationFixture` compose les **vrais** services avec `AddArchiViewerPresentation()`, mais remplace les
dépendances WPF par des faux :

- dialogues scriptables ;
- minuteries manuelles ;
- mesure de texte simplifiée ;
- polices fictives.

Le fichier de paramètres est temporaire. Un test peut ajouter ses propres services, par exemple un faux moteur de
mise en page :

```csharp
using var fixture = new PresentationFixture(services => services.AddLayoutEngine<ShiftLayoutEngine>());
fixture.Load([Node(100, 100), Node(400, 100)]);
fixture.Shell.Toolbox.OptimizeCommand.Execute(null);
Assert.Equal("…", fixture.Status);
```

`fixture.Shell` est le `MainWindowViewModel`. `fixture.Diagram` et `fixture.Properties` sont ceux de l’onglet actif.

## Faux moteurs de mise en page

`Support/` contient plusieurs moteurs factices, chacun pour une situation :

| Moteur | Sert à |
|---|---|
| `ShiftLayoutEngine` | décaler toutes les formes : vérifier qu’un résultat est appliqué |
| `NoImprovementEngine` | ne rien trouver : vérifier le message « aucune meilleure disposition » |
| `GatedLayoutEngine` | attendre une « porte » (`ManualResetEventSlim`) : observer l’état occupé pendant le calcul |
| `RoutingLayoutEngine` | moteur conseillé pour les dépendances, qui rend aussi des points de passage : vérifier le choix du moteur et l’application des tracés |
| `FakeLayoutEngine` | tout placer à l’origine : remplir le catalogue avec des moteurs nommés |

Une commande asynchrone se teste avec `await command.ExecuteAsync(null)` (`AsyncRelayCommand`).

## Vérifier qu’une optimisation de performance ne change rien

Les moteurs sont déterministes : un même document donne toujours exactement les mêmes positions et les mêmes tracés.
On peut donc vérifier qu’une modification « pour aller plus vite » ne change aucun résultat :

1. avant la modification, enregistrer pour quelques diagrammes variés (la démonstration, une analyse de solution,
   des graphes générés denses ou peu denses, droits, Manhattan et spline) les positions, les tracés et le bilan
   rendus par `Compute`, avec assez de décimales (4 suffisent) ;
2. après la modification, refaire le même enregistrement ;
3. comparer les deux fichiers octet par octet.

Un écart, même minime, signale un changement de résultat. Il est acceptable seulement s’il est voulu, mesuré
(croisements, liens sous une forme, durée) et signalé. Toutes les optimisations de décembre 2026 (cache des tracés,
essais en parallèle, croisements mémorisés) ont été vérifiées ainsi sur 11 diagrammes.

**Mesurer une durée.** Mesurer dans une version compilée, sans débogueur, et définir `DOTNET_gcServer=1` pour être
dans les conditions de l’application (ramasse-miettes serveur). Les tests eux-mêmes n’en ont pas besoin.

## Règles de la maison

- **Discipline de travail.** Chaque étape doit compiler et passer tous les tests avant le commit. Les commits sont
  petits, et leur message est en français.
- **Comportements visibles.** Tout comportement visible (message de la barre d’état, confirmation, ordre des
  onglets) est vérifié par un test sur le texte exact.
- **Code internal.** Le code interne des deux moteurs de mise en page est testable grâce à `InternalsVisibleTo`.
- **Un type par fichier**, tests compris : un faux service va dans son propre fichier de `Support/`.
- **Déterminisme.** Les tests ne dépendent ni de l’heure ni du hasard. Le moteur de mise en page est déterministe,
  et un test le vérifie.
- **Interface WPF.** Elle n’est pas testée automatiquement. On la vérifie en lançant l’application, avec le diagramme
  de démonstration.
