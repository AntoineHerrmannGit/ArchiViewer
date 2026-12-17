# Architecture technique

## Vue d’ensemble

La solution `ArchiViewer.slnx` regroupe ses projets en cinq familles. Chaque
projet a une responsabilité unique. Les dépendances vont toujours **vers le bas** du schéma ci-dessous.

```mermaid
flowchart TD
    subgraph GUI
        App[ArchiViewer.App] --> Views[UI.Views]
        Views --> Controls[UI.Controls]
        Views --> Presentation
    end
    subgraph Analysis
        DotNet[Analysis.DotNet] --> AnalysisContract[Analysis]
    end
    subgraph Core
        Physics[Layout.Physics] --> Layout
        Layered[Layout.Layered] --> Layout
        Physics --> Geometry
        Layered --> Geometry
        Layout --> Geometry
        Editing --> Geometry
        ShapeLibrary
    end
    subgraph Services
        Persistence --> Storage
        Settings --> Storage
    end
    App --> Physics
    App --> Layered
    App --> DotNet
    App --> Storage
    Presentation --> Editing
    Presentation --> Layout
    Presentation --> ShapeLibrary
    Presentation --> AnalysisContract
    Presentation --> Persistence
    Presentation --> Settings
    Controls --> Domain
    Geometry --> Domain
    Editing --> Domain
    Layout --> Domain
    ShapeLibrary --> Domain
    AnalysisContract --> Domain
    DotNet --> Domain
    Persistence --> Domain
```

Le schéma est dense ; la règle à retenir est simple : **un projet ne référence que des projets des familles du
dessous** (GUI → Analysis / Core / Services → Domain), jamais l’inverse. Le compilateur le garantit : une référence
vers le haut ne compile pas, faute de référence de projet. Le tableau ci-dessous donne les références exactes.

La famille **Analysis** produit des `DiagramDocument` à partir d’une source extérieure (une solution .NET). Le
contrat commun (`ArchiViewer.Analysis`) ne dépend que de Domain ; Presentation l’utilise sans connaître aucun
langage. Chaque langage est un projet à part, enregistré par l’application.

| Projet | Famille | Rôle | Dépend de |
|---|---|---|---|
| `ArchiViewer.Domain` | Domain | Modèle de données : `DiagramDocument`, `DiagramNode`, `DiagramEdge`, couleurs et styles, contrat `IDiagramSerializer` | — |
| `ArchiViewer.Geometry` | Core | Primitives 2D, contours des formes (un `ShapeOutline` par type, catalogue `ShapeOutlines`), tracés des liens (droit, Manhattan, spline), Bézier | Domain |
| `ArchiViewer.Editing` | Core | `DiagramEditor` : toutes les modifications, l’historique, l’index, les plans, la mesure du texte | Domain, Geometry |
| `ArchiViewer.Layout` | Core | Contrat des moteurs de mise en page (`ILayoutEngine`, `LayoutResult`, `LayoutReport`, `LayoutProgress`), enregistrement du calcul (`Recording/` : `LayoutRecording`, `LayoutTrace`, `LayoutLivePoint`) et catalogue | Domain, Geometry |
| `ArchiViewer.Layout.Physics` | Core | Moteur physique d’« Optimiser le diagramme », conseillé pour les dessins | Layout, Geometry |
| `ArchiViewer.Layout.Layered` | Core | Moteur « Arbre de dépendances », conseillé pour les diagrammes de dépendances | Layout, Geometry |
| `ArchiViewer.ShapeLibrary` | Core | Bibliothèques de formes : `ShapeTemplate` (tuile : vignette 24 × 24 et forme créée ; `IconTemplate` crée une icône, `BasicShapeTemplate` une forme de base), `IShapeLibrary`, catalogue, bibliothèques fournies (dont « Formes de base ») | Domain |
| `ArchiViewer.Analysis` | Analysis | Contrat des langages d’analyse (`ICodeAnalyzer`, options, catalogue, mesure du texte `IAnalysisTextMeasurer`) | Domain |
| `ArchiViewer.Analysis.DotNet` | Analysis | Analyse d’une solution .NET (`.sln`, `.slnx`, projets) et diagramme de ses dépendances ; voir [Analyse des solutions](analyse-solutions.md) | Analysis |
| `ArchiViewer.Storage` | Services | Écriture atomique de fichiers (`IFileStorage`) | — |
| `ArchiViewer.Persistence` | Services | JSON (sérialisation stricte, validation), exports JSON, DOT, GraphML et CSV, imports des mêmes formats, `IDiagramFileService` | Domain, Storage |
| `ArchiViewer.Settings` | Services | Paramètres utilisateur (`UserSettings`, `IUserSettingsStore`) | Storage |
| `ArchiViewer.Presentation` | GUI | ViewModels MVVM **sans référence à WPF** : coquille, page d’accueil, analyse, onglets, diagramme, propriétés, boîte à outils | Editing, Layout, Persistence, Settings, Analysis, ShapeLibrary |
| `ArchiViewer.UI.Controls` | GUI | Briques WPF réutilisables : thèmes, convertisseurs, palette, rendu des remplissages | Domain |
| `ArchiViewer.UI.Views` | GUI | Vues XAML et code-behind de vue | Presentation, UI.Controls |
| `ArchiViewer.App` | GUI | Point d’entrée : composition des services, fenêtre principale, implémentations WPF des services d’interface ; ramasse-miettes serveur (voir plus bas) | UI.Views, Storage, Layout.Physics, Layout.Layered, Analysis.DotNet |
| `ArchiViewer.Tests` | Tests | Tests xUnit de tous les projets non visuels | tout sauf App, UI.Views et UI.Controls |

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

## Organisation du code dans un projet

- **Un fichier, un type.** Chaque fichier déclare un seul type (classe, interface, record, enum…), et porte son nom.
  Les types imbriqués sont sortis dans leur propre fichier. C’est vrai aussi des tests (faux services dans
  `tests/ArchiViewer.Tests/Support/`). On trouve donc un type en cherchant son nom de fichier.
- **Un dossier par thème** dans chaque projet. Exemples : `Geometry/Edges` (liens), `Geometry/Shapes` (formes),
  `Layout.Physics/Search` (recherches), `Layout.Physics/Evaluation` (note), `Editing/History` (historique).
- **Grandes classes en partielles par thème.** Une classe qui a beaucoup de responsabilités voisines est découpée en
  fichiers `Type.Theme.cs`. Le fichier `Type.cs` garde l’état et la mécanique commune ; chaque partielle regroupe
  un thème :

  | Classe | Partielles |
  |---|---|
  | `DiagramEditor` (Editing) | `.Nodes` (formes, textes, mise en page appliquée), `.Edges` (liens, poignées, points d’attache), `.Dependencies` (nature du diagramme, cycles), `.Layers` (plans) |
  | `DiagramViewModel` (Presentation) | `.Canvas` (zoom, étendue), `.Nodes`, `.Gestures`, `.Connections` (création de liens), `.ContextMenus`, `.TitleEditing`, `.Synchronization` (événements de l’éditeur), `.Dependencies`, `.Background` (traitements longs) |
  | `MainWindowViewModel` (Presentation) | `.Tabs` (onglets), `.Files` (ouvrir, enregistrer, exporter), `.Import`, `.Start` (accueil, récents), `.Analysis` |
  | `DiagramSurface` (UI.Views) | `.Mouse`, `.Panning`, `.Scrolling`, `.Export`, `.DragDrop` |

- **Méthodes en étapes nommées.** Un long calcul s’écrit comme une suite d’appels à des méthodes qui portent le nom
  de l’étape (exemple : `PhysicsLayoutEngine.Compute` appelle `SearchStarts`, `Refine`, `Clear`). On lit la
  méthode principale comme une table des matières.
- **Code commun mis en commun.** Une règle utilisée à plusieurs endroits vit à un seul endroit. Exemples : la mesure
  des défauts des liens (`LinkFaults`) pour le dessin et les deux optimiseurs ; la poussée d’une forme hors d’un
  segment (`SegmentSide`) pour deux recherches du moteur physique.

## Injection de dépendances

Chaque projet expose **une** méthode d’extension `AddArchiViewerXxx()`. Elle enregistre ses services et appelle
celles des projets dont il dépend. Les enregistrements utilisent `TryAdd…` : on peut appeler une méthode plusieurs
fois, et un test peut remplacer un service en l’enregistrant d’abord.

```csharp
// App.xaml.cs — composition de l’application
services.AddArchiViewerStorage();
services.AddArchiViewerPresentation();        // Editing, Layout, Persistence, Settings…
services.AddArchiViewerPhysicsLayout();       // moteur « physique », conseillé pour les dessins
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
| `IShapeLibrary` | `IShapeLibraryCatalog` (via `AddShapeLibrary<T>()`) : un groupe de la section « Formes » de la boîte à outils |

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

## Exécution et performances

- **Traitements longs** : toujours par `DiagramViewModel.RunExclusiveAsync`, sur une copie du document (voir
  [Édition et historique](edition-historique.md#traitements-en-arrière-plan-diagramviewmodelbackgroundcs)).
- **Parallélisme sans perte de déterminisme** : le moteur physique lance ses départs et ses essais sur plusieurs fils,
  mais relit toujours les résultats dans un ordre fixe ; le résultat ne dépend ni du nombre de cœurs ni de l’ordre
  d’exécution des fils.
- **Ramasse-miettes serveur** (`<ServerGarbageCollection>true</ServerGarbageCollection>` dans
  `ArchiViewer.App.csproj`) : le calcul des tracés alloue beaucoup sur plusieurs fils ; avec le ramasse-miettes
  « poste de travail », chaque collecte les arrêtait tous et l’optimisation était deux fois plus lente. Coût : environ
  20 Mo de mémoire au repos.
- **Caches à durée courte** : les calculs coûteux sont mémorisés le temps d’une opération (un arrangement des liens :
  `TraceCache`), jamais au-delà ; il n’y a pas d’état caché à invalider.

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
