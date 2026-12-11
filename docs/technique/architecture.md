# Architecture technique

## Vue d’ensemble

La solution `ArchiViewer.slnx` regroupe ses projets en cinq familles. Chaque
projet a une responsabilité unique. Les dépendances vont toujours **vers le bas** du schéma ci-dessous.

```
GUI       ArchiViewer.App ──► UI.Views ──► UI.Controls
              │                  │
              │                  ▼
              │             Presentation (ViewModels, sans WPF)
              │              │    │     │       │
Core          ▼              ▼    ▼     │       │
         Layout.Physics ─► Layout  Editing      │
              │              │       │          │
              └──────► Geometry ◄────┘          │
                             │                  │
Services                     │    Persistence  Settings
                             │        │   └──┬───┘
                             │        │   Storage
Domain                       ▼        ▼
                        ArchiViewer.Domain (aucune dépendance)
```

La famille **Analysis** produit des `DiagramDocument` à partir d’une source extérieure (une solution .NET). Le
contrat commun (`ArchiViewer.Analysis`) ne dépend que de Domain ; Presentation l’utilise sans connaître aucun
langage. Chaque langage est un projet à part, enregistré par l’application.

| Projet | Famille | Rôle | Dépend de |
|---|---|---|---|
| `ArchiViewer.Domain` | Domain | Modèle de données : `DiagramDocument`, `DiagramNode`, `DiagramEdge`, couleurs et styles, contrat `IDiagramSerializer` | — |
| `ArchiViewer.Geometry` | Core | Primitives 2D, contours des formes, tracés des liens (droit, Manhattan, spline), Bézier | Domain |
| `ArchiViewer.Editing` | Core | `DiagramEditor` : toutes les modifications, l’historique, l’index, les plans, la mesure du texte | Domain, Geometry |
| `ArchiViewer.Layout` | Core | Contrat des moteurs de mise en page (`ILayoutEngine`, `LayoutResult`, `LayoutReport`, `LayoutProgress`) et catalogue | Domain, Geometry |
| `ArchiViewer.Layout.Physics` | Core | Moteur physique d’« Optimiser le diagramme », conseillé pour les dessins | Layout, Geometry |
| `ArchiViewer.Layout.Layered` | Core | Moteur « Arbre de dépendances », conseillé pour les diagrammes de dépendances | Layout, Geometry |
| `ArchiViewer.ShapeLibrary` | Core | Bibliothèques de formes : `ShapeTemplate` (icône en tracé 24 × 24), `IShapeLibrary`, catalogue, trois bibliothèques fournies | Domain |
| `ArchiViewer.Analysis` | Analysis | Contrat des langages d’analyse (`ICodeAnalyzer`, options, catalogue, mesure du texte `IAnalysisTextMeasurer`) | Domain |
| `ArchiViewer.Analysis.DotNet` | Analysis | Analyse d’une solution .NET (`.sln`, `.slnx`, projets) et diagramme de ses dépendances ; voir [Analyse des solutions](analyse-solutions.md) | Analysis |
| `ArchiViewer.Storage` | Services | Écriture atomique de fichiers (`IFileStorage`) | — |
| `ArchiViewer.Persistence` | Services | JSON (sérialisation stricte, validation), exports JSON, DOT, GraphML et CSV, imports des mêmes formats, `IDiagramFileService` | Domain, Storage |
| `ArchiViewer.Settings` | Services | Paramètres utilisateur (`UserSettings`, `IUserSettingsStore`) | Storage |
| `ArchiViewer.Presentation` | GUI | ViewModels MVVM **sans référence à WPF** : coquille, page d’accueil, analyse, onglets, diagramme, propriétés, boîte à outils | Editing, Layout, Persistence, Settings, Analysis, ShapeLibrary |
| `ArchiViewer.UI.Controls` | GUI | Briques WPF réutilisables : thèmes, convertisseurs, palette, rendu des remplissages | Domain |
| `ArchiViewer.UI.Views` | GUI | Vues XAML et code-behind de vue | Presentation, UI.Controls |
| `ArchiViewer.App` | GUI | Point d’entrée : composition des services, fenêtre principale, implémentations WPF des services d’interface | UI.Views, Storage, Layout.Physics, Analysis.DotNet |
| `ArchiViewer.Tests` | Tests | Tests xUnit de tous les projets non visuels | tout sauf App et UI |

### Pourquoi cette séparation

- **Tout ce qui est testable vit hors de WPF.** Domain, Core, Services et Presentation ne référencent pas WPF. On les
  teste avec xUnit sans fenêtre.
- **Le cœur ne connaît pas l’interface.** `DiagramEditor` ignore qu’il existe des ViewModels. Le moteur de mise en
  page ignore qu’il existe un éditeur : il reçoit un `DiagramDocument` et rend des positions.
- **Les dépendances techniques de l’interface passent par des interfaces** déclarées dans
  `Presentation/Infrastructure` et implémentées dans `App/Services` :

  | Interface | Rôle |
  |---|---|
  | `IDialogService` | boîtes de dialogue |
  | `IThemeService` | application du thème |
  | `IFontCatalog` | liste des polices |
  | `IImageLoader` | chargement des images |
  | `IShapeImageRenderer` | icône d’un modèle de bibliothèque rendue en PNG (image de la forme) |
  | `IUiTimerFactory` | minuteries |
  | `IDiagramImageExporter` | export PNG |
  | `INodeTextMeasurer` | mesure du texte (déclarée dans Editing) |

## Injection de dépendances

Chaque projet expose **une** méthode d’extension `AddArchiViewerXxx()`. Elle enregistre ses services et appelle
celles des projets dont il dépend. Les enregistrements utilisent `TryAdd…` : on peut appeler une méthode plusieurs
fois, et un test peut remplacer un service en l’enregistrant d’abord.

```csharp
// App.xaml.cs — composition de l’application
services.AddArchiViewerStorage();
services.AddArchiViewerPresentation();        // Editing, Layout, Persistence, Settings…
services.AddArchiViewerPhysicsLayout();       // moteur « physique » ajouté au catalogue (moteur par défaut)
services.AddArchiViewerLayeredLayout();       // moteur « arbre de dépendances »
services.AddArchiViewerDotNetAnalysis();      // langage d’analyse .NET ajouté au catalogue
services.AddSingleton<INodeTextMeasurer, WpfTextMeasurer>();
services.AddSingleton<IDialogService, WpfDialogService>();
// … autres implémentations WPF
```

Durées de vie à retenir :

| Service | Durée | Raison |
|---|---|---|
| `MainWindowViewModel`, `StatusBarViewModel`, `DiagramAppearance` | singleton | uniques pour la fenêtre ; l’apparence (thème, police) est partagée par tous les onglets |
| `DiagramEditor`, `DiagramViewModel` | **transient** | un par onglet (document) |
| `IDocumentFactory` | singleton | fabrique un `DocumentViewModel` complet par onglet (via `ActivatorUtilities`) |
| Routeurs, sérialiseur, exporteurs, moteurs de mise en page | singleton | sans état |

**Points d’extension** : ce sont des collections enregistrées avec `TryAddEnumerable`.

| Collection | Catalogue qui l’expose |
|---|---|
| `IEdgeRouter` | `IEdgeRouterCatalog` |
| `IDiagramExporter` | `IDiagramExporterCatalog` |
| `IDiagramImporter` | `IDiagramImporterCatalog` : sous-menu Fichier › Importer |
| `ILayoutEngine` | `ILayoutEngineCatalog` (via `AddLayoutEngine<T>()`) ; `RecommendedFor(kind)` choisit le moteur conseillé (`IsRecommendedFor`) |
| `ICodeAnalyzer` | `ICodeAnalyzerCatalog` (via `AddCodeAnalyzer<T>()`) |
| `IStartAction` | tuiles de la page d’accueil (`StartPageViewModel`, triées par `Order`) |
| `IShapeLibrary` | `IShapeLibraryCatalog` (via `AddShapeLibrary<T>()`) : section « Bibliothèques » de la boîte à outils |

Ajouter un format d’export ou d’import, un tracé de lien, un moteur de mise en page, un langage d’analyse, une tuile
d’accueil ou une bibliothèque de formes revient à écrire une classe et à l’enregistrer. Aucune autre classe n’est modifiée.

## MVVM

- **CommunityToolkit.Mvvm 8.4, sans générateurs de source.** Les propriétés sont écrites à la main avec
  `SetProperty(ref _champ, value)`. Les commandes sont des `RelayCommand` créées dans le constructeur. Le code reste
  lisible tel quel et ne dépend pas d’un générateur.
- **Arborescence des ViewModels** :

  ```
  MainWindowViewModel                 (coquille : menus, onglets, paramètres, barre d’état)
   └─ Documents : DocumentViewModel*  (un par onglet)
        ├─ Diagram    : DiagramViewModel     (canevas, sélection, gestes ; possède un DiagramEditor)
        ├─ Properties : PropertiesViewModel  (panneaux forme / lien / groupe / plans)
        └─ Toolbox    : ToolboxViewModel     (commandes de la boîte à outils, dont LayoutCommand)
  ```

- **Raccourcis de la coquille.** `MainWindowViewModel` expose `Diagram`, `Properties`, `Toolbox`, `CurrentFile` et
  `DocumentTitle`, qui suivent l’onglet actif. La fenêtre principale se lie donc toujours au même objet.
- **Code-behind des vues.** Il ne contient que ce qui est purement visuel :
  - le pilotage du `ScrollViewer` (zoom, recentrage) ;
  - la capture de la souris ;
  - les raccourcis clavier de la fenêtre.

  Les décisions restent dans les ViewModels.

## Conventions

- **Langue** : code, commentaires et messages d’interface en **français**. Exemples : `Diagramme optimisé`,
  `Le diagramme contient un lien invalide.`
- **Typographie** : apostrophe typographique (’) et guillemets français (« ») dans les messages.
- **Compilation stricte** : .NET 10, `Nullable` activé, `TreatWarningsAsErrors`. La gestion centralisée des paquets
  passe par `Directory.Packages.props`, et les propriétés communes sont dans `Directory.Build.props`.
- **Accès interne** : visibilité `internal` pour les détails d’implémentation, avec `InternalsVisibleTo` vers
  `ArchiViewer.Tests` quand un test doit y accéder (c’est le cas du moteur physique).
- **Exceptions** :
  - pour un fichier invalide : `InvalidDataException`, avec un message destiné à l’utilisateur ;
  - pour une erreur d’entrée/sortie : `IOException` ou `UnauthorizedAccessException`, interceptées par la coquille
    et affichées dans la barre d’état ou dans une boîte de dialogue.
- **Erreurs imprévues** : `App` intercepte les exceptions non gérées et affiche `ExceptionWindow`.
