# Tests et compilation

## Prérequis

- Windows, car l’application est en WPF.
- SDK .NET 10.

## Commandes

```powershell
dotnet build .\ArchiViewer.slnx                    # toute la solution (les avertissements sont des erreurs)
dotnet test  .\ArchiViewer.slnx                    # tous les tests (≈ 420, une douzaine de secondes)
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
| `Layout/` | catalogue des moteurs, moteur physique, diagnostics (désactivés par défaut) |
| `Analysis/` | lecture des solutions et des projets, diagramme de dépendances |
| `Persistence/` | sérialisation, format strict, validation, exports |
| `Settings/` | lecture et écriture des paramètres, valeurs invalides |
| `Storage/` | écriture atomique |
| `Presentation/` | ViewModels : coquille, onglets, canevas et gestes, propriétés, optimisation |
| `Support/` | `PresentationFixture`, `TestServices`, faux services |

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

## Règles de la maison

- **Discipline de travail.** Chaque étape doit compiler et passer tous les tests avant le commit. Les commits sont
  petits, et leur message est en français.
- **Comportements visibles.** Tout comportement visible (message de la barre d’état, confirmation, ordre des
  onglets) est vérifié par un test sur le texte exact.
- **Code internal.** Le code interne du moteur physique est testable grâce à `InternalsVisibleTo`.
- **Déterminisme.** Les tests ne dépendent ni de l’heure ni du hasard. Le moteur de mise en page est déterministe,
  et un test le vérifie.
- **Interface WPF.** Elle n’est pas testée automatiquement. On la vérifie en lançant l’application, avec le diagramme
  de démonstration.
