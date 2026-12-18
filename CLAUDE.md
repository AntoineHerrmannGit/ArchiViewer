# ArchiViewer : contexte de travail pour Claude

Ce fichier est un résumé dense, chargé à chaque session pour éviter de relire toute la solution. Il faut **le
tenir à jour** à chaque changement structurant. Les détails sont dans `docs/` : consulter la page utile plutôt que
de parcourir le code (`docs/technique/flux.md` : les parcours de bout en bout ; `prise-en-main.md` et
`glossaire.md` : pour un nouveau développeur).

## En bref

- **Application** : éditeur de diagrammes d’architecture, WPF, .NET 10, Windows. Formes (rectangle, ellipse, losange, triangle, hexagone, octogone, parallélogramme, cylindre, document, nuage ;
  la note : titre et zone de texte ; l’icône : logo vectoriel sans cadre, titre dessous), liens (droit, Manhattan,
  spline ; une source et une cible par lien), groupes, plans, onglets multi-documents. Enregistrement JSON ; export
  JSON / DOT / GraphML / CSV / PNG ; import JSON / DOT / GraphML / CSV.
  Nature du diagramme : « Dessin » ou « Dépendances » (sans cycle). Deux optimiseurs en arrière-plan, choisis par un
  menu : physique (dessins) et arbre de dépendances (étages, liens à points de passage). Page d’accueil (tuiles « Dessiner » / « Analyser du code », 10 récents) et analyse de solutions .NET.
- **Branche de travail** : `refactor/architecture` (branche principale : `main`). Solution : `ArchiViewer.slnx`.
- **Paquets** : CommunityToolkit.Mvvm 8.4.0, Microsoft.Extensions.DependencyInjection 10.0.x, xUnit 2.9.3.
- **Configuration commune** : versions centralisées dans `Directory.Packages.props`. `Directory.Build.props` active
  `Nullable` et `TreatWarningsAsErrors`.

```powershell
dotnet build .\ArchiViewer.slnx                      # doit finir avec 0 erreur (avertissement = erreur)
dotnet test  .\ArchiViewer.slnx                      # ≈ 780 tests, ~20 s ; tous verts avant chaque commit
dotnet test  .\tests\ArchiViewer.Tests --filter "FullyQualifiedName~DocumentTabs"
dotnet run   --project .\src\GUI\ArchiViewer.App     # exécutable : src/GUI/ArchiViewer.App/bin/Debug/net10.0-windows/ArchiViewer.exe
```

## Règles de travail (validées par l’utilisateur)

- **Langue** : code, commentaires, messages d’interface et messages de commit en **français**. Typographie
  française : ’ « » →.
- **MVVM** : CommunityToolkit.Mvvm **sans générateurs de source**. `SetProperty` écrit à la main, `RelayCommand` /
  `AsyncRelayCommand` créées dans le constructeur.
- **Un fichier, un objet, une responsabilité** : un seul type par fichier (types imbriqués compris), nommé comme
  lui ; les classes partielles `Type.Partie.cs` sont admises. Tests compris (faux services dans `Support/`).
- **Injection** : une extension `AddArchiViewerXxx()` par projet, enregistrements en `TryAdd…`. Les points
  d’extension sont enregistrés par `TryAddEnumerable`.
- **Discipline** :
  - compiler et lancer les tests à chaque étape ;
  - petits commits ;
  - signaler toute différence fonctionnelle ;
  - **demander avant toute décision importante**.
- **Tests** : xUnit pour tout ce qui n’est pas WPF. Les messages visibles (barre d’état, dialogues) sont vérifiés
  au texte exact.
- **Commits** : terminer par `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Ne pas pousser sans demande.
- **Paramètres utilisateur** : `%AppData%\ArchiViewer\settings.json`. Le sauvegarder puis le restaurer si on le
  modifie pour une capture.

## Carte de la solution (dépendances vers le bas)

| Projet (`src/…`) | Rôle | Fichiers clés |
|---|---|---|
| `Domain/ArchiViewer.Domain` | modèle pur | `Diagrams/DiagramDocument.cs` (sans version, `Kind`), `DiagramNodeFactory.cs` (valeurs par défaut d’une nouvelle forme), `DiagramNode.cs` (`Body`, `ShowBodySeparator` pour les notes, `Icon` : tracé 24 × 24, `IconPath.IsValid`), `DiagramEdge.cs` (`Waypoints`, `SourceAnchor` / `TargetAnchor` : `EdgeAnchor` côté + rang, `ResetRoute`), `NodeSide.cs`, `DependencyGraph.cs` (`FindCycle`), `Styling/*` |
| `Core/ArchiViewer.Geometry` | géométrie sans WPF | `Edges/EdgeShapeBuilder.cs` (une figure, une flèche d’arrivée ; `TraceCache` : tracés mémorisés pendant un arrangement ; `LinkFaults` : défauts mesurés partout pareil ; `BuildAll` : liens écartés ; `SearchShapes` : tracé de recherche de l’optimiseur), `Edges/EdgeEndSpreading.cs`, `Edges/ManhattanTrackSpreading.cs` (pistes séparées), `Edges/EdgeEndUntangling.cs` (dénouage), `Edges/EdgeLabelSpreading.cs` (libellés qui se recouvriraient glissés le long de leur lien, au dessin, avec la mesure des libellés), `Edges/EdgeAnchorGeometry.cs` et `AnchoredRoutes.cs` (points d’attache fixés), `Edges/ManhattanPaths.cs` et `ManhattanPathChoice.cs` (chemins I, Z, L, U, détours, sortie de 24 px ; choix au dessin), `Arrange` / `EdgeLayoutMemory` (ordre et chemins figés pendant un glissement), `Edges/IEdgeLabelMeasurer.cs` (et `EstimatedEdgeLabelMeasurer`), `*EdgeRouter.cs` (Manhattan : points de passage), `Shapes/NodeGeometry.cs`, `Shapes/ShapeOutlines.cs` (catalogue : `For(type)`) et `Shapes/Outlines/` (un `ShapeOutline` par type : dessin, contour, sortie d’une droite, défauts ; `ProportionalOutline` : forme définie par son seul tracé), `Shapes/NodeOutline.cs` (contour où s’arrêtent les liens, écart 3 px), `Edges/EdgeClipping.cs` (tracé centre à centre coupé aux contours), `Shapes/Geometry2D.cs` (segments, formes), `Paths/PathFlattening.cs` |
| `Core/ArchiViewer.Editing` | **seul point d’écriture** | `DiagramEditor.cs` (document, historique ; partielles `.Nodes`, `.Edges`, `.Dependencies`, `.Layers` ; `Preview…` sans historique, puis `Commit()` ; `ApplyLayout`, `PreviewLayout` (relecture, sans historique), `TrySetKind`, `FindCycleWith`), `History/DiagramHistory.cs` (instantanés, 100 entrées), `Text/TextNodeSizing.cs` et `Text/NoteLayout.cs` (hauteur des textes et des notes) |
| `Core/ArchiViewer.Layout` | contrat des moteurs | `ILayoutEngine` (`IsRecommendedFor(kind)`), `LayoutResult` (`EdgeRoutes` facultatifs, `Trace`) / `LayoutReport` (valeurs avant et après), `LayoutProgress` / `LayoutFaults` (avancement publié par `Compute`, facultatif), `Recording/` (`LayoutRecording` demandé à `Compute` (`Live` : notes en direct), `LayoutTrace` : pistes, images, chemin retenu ; `FrameThinning` : 60 images par piste), `LayoutEngineCatalog` (`Default` = premier, `RecommendedFor`) |
| `Core/ArchiViewer.Layout.Layered` | « Arbre de dépendances » | `LayeredLayoutEngine.cs` (id `arbre`), `Ranking/FloorAssignment`, `Ordering/CrossingReduction` (médianes, échanges, tamisage, 26 départs), `Placement/HorizontalPlacement` (régression isotone), `Placement/ColumnPlacement` (un décalage par lien), `Routing/ChannelRouter` (pistes entre étages), `Routing/PortUntangling` (échange de points d’attache), `Routing/AutomaticRouteChoice` (tracé automatique gardé lien par lien), `Evaluation/LayoutQuality` ; voir `docs/technique/mise-en-page-arbre.md` |
| `Core/ArchiViewer.ShapeLibrary` | bibliothèques de formes | `ShapeTemplate.cs` (abstrait : vignette SVG 24 × 24, `CreateNode`, `Matches` sans accents ; `IconTemplate` crée une icône, `NoteTemplate` une note à logo (éléments de code), `BasicShapeTemplate` une forme de base via `DiagramNodeFactory`), `IShapeLibrary` (point d’extension, `AddShapeLibrary<T>()`), `ShapeLibraryCatalog`, `Libraries/*` (Formes de base : 12 types ; Infrastructure, Clients, Sécurité et suivi : 21 icônes ; Structure de code : 15 notes C# ; Décisions et pipelines : 5 formes de logigramme, 14 icônes), `LibrarySearch` (recherche : modèles, sinon début du nom de la bibliothèque), `Icons/ShapeIcons.cs` |
| `Core/ArchiViewer.Layout.Physics` | « Optimiser » | `PhysicsLayoutEngine.cs` (étapes nommées : `LayoutBaseline`, `SearchStarts`, `Refine`, `Clear` ; `IsWorthApplying`), `Search/StartSearch.cs` (recherche d’un départ), `Search/TrialWorkers.cs` (essais en parallèle), `PhysicsLayoutOptions.cs`, `Simulation/` (dont `PullSimulation` : tirage d’une forme par ses liens), `Search/` (dont longs déplacements, `LinkPullSearch` : raccourcissement des liens, `SearchProgress` : avancement partagé par les départs), `Starts/`, `Evaluation/LayoutEvaluator.cs`, `Clustering/AdjacencyOrdering.cs`, `Model/LayoutModel.cs` (satellites de texte) |
| `Analysis/ArchiViewer.Analysis` | contrat des langages | `ICodeAnalyzer` (options `ToggleOption` / `ChoiceOption`), `AnalysisResult`, `CodeAnalyzerCatalog.cs`, `AddCodeAnalyzer<T>()`, `Text/IAnalysisTextMeasurer` (mesure du texte, estimation par défaut) |
| `Analysis/ArchiViewer.Analysis.DotNet` | solution .NET → diagramme | `Reading/` (`SolutionFileReader`, `ProjectFileReader` : XML direct sans MSBuild, `SolutionAnalyzer`), `Model/SolutionModel.cs`, `Diagram/DependencyDiagramBuilder.cs` (couches, identifiants déterministes), `DotNetSolutionAnalyzer.cs` (id `dotnet`) ; voir `docs/technique/analyse-solutions.md` |
| `Services/ArchiViewer.Storage` | écriture atomique | `AtomicFileStorage.cs` |
| `Services/ArchiViewer.Persistence` | JSON strict, validation, exports, imports | `Json/JsonDiagramSerializer.cs` (toutes les propriétés exigées, inconnues refusées), `Validation/DiagramValidator.cs`, `Export/` (JSON, DOT, GraphML, CSV), `Import/` (`IDiagramImporter`, `ImportPlacement` : grille ; `Dot/` : lecteur DOT), `Interchange/` (propriétés échangées par réflexion, `ColorMatcher`) ; voir `docs/technique/fichiers-parametres.md` |
| `Services/ArchiViewer.Settings` | `UserSettings` (record, `Equals` sur le contenu des listes) | `JsonUserSettingsStore.cs`, `DocumentTabPlacement*.cs`, `RecentItem.cs` (récents, 10 au plus ; aussi `OpenTabs`, les onglets à rouvrir) |
| `GUI/ArchiViewer.Presentation` | ViewModels **sans WPF** | voir ci-dessous |
| `GUI/ArchiViewer.UI.Controls` | thèmes, pinceaux, convertisseurs | `Themes/ThemeResources.cs`, `Rendering/DiagramBrushes.cs` |
| `GUI/ArchiViewer.UI.Views` | vues XAML | `Documents/DocumentHostView.xaml` (onglets, voile « occupé », page d’accueil), `Start/StartPageView`, `CodeAnalysis/AnalysisWindow`, `Diagram/DiagramSurface.xaml(.cs)` (partielles `.Mouse`, `.Panning`, `.Scrolling`, `.Export`, `.DragDrop`), `NodeElement`, `EdgeElement`, `Toolbox/`, `Properties/`, `Settings/` |
| `GUI/ArchiViewer.App` | composition, fenêtre | `App.xaml.cs` (`AddArchiViewerApplication`), `MainWindow.xaml(.cs)` (raccourcis, `Closing` → `ConfirmShutdown`, panneaux latéraux masqués sur l’accueil), `Services/Wpf*.cs` (dont `WpfAnalysisTextMeasurer`), `PngDiagramExporter.cs` |

Fichiers principaux de **Presentation** :

| Fichier | Contenu |
|---|---|
| `Shell/MainWindowViewModel.cs`, `.Tabs.cs`, `.Files.cs` | onglets, Nouveau / Ouvrir / Enregistrer / Fermer, `ConfirmShutdown`, paramètres, raccourcis vers l’onglet actif |
| `Shell/MainWindowViewModel.Start.cs`, `.Analysis.cs` | accueil, récents, reprise d’une analyse ; dialogue et exécution d’une analyse, avertissements |
| `Start/*` | `IStartAction` (tuiles, point d’extension), `StartPageViewModel`, `AnalysisSnapshotStore` (`Analyses\{id:N}.json`) |
| `CodeAnalysis/*` | `AnalysisDialogViewModel` (`TryAccept`, messages exacts), options rendues génériquement |
| `Documents/DocumentViewModel.cs`, `DocumentFactory.cs` | un document par onglet : Diagram, Properties, Toolbox ; `ShowsStartPage`, `Analysis` (origine), `IsPristine` |
| `Diagram/DiagramViewModel*.cs` | une partielle par thème : `.Canvas` (zoom), `.Nodes`, `.Gestures`, `.Connections`, `.ContextMenus`, `.TitleEditing`, `.Synchronization` (événements de l’éditeur) ; `.Background.cs` : `RunExclusiveAsync` (avec ou sans avancement `BusyProgress`), `IsBusy` / `IsEditable`, `BusyFraction` / `BusyDetail`, annulation, `Release()` |
| `Toolbox/ToolboxSections.cs` | menu dépliant « Formes » (`AreShapesOpen`, replié au départ), état partagé par les onglets (singleton) |
| `Toolbox/ShapeLibraryViewModel.cs` | contenu du menu « Formes » : une tuile par modèle, groupes par bibliothèque (`IsExpanded` : tous repliés au départ, dépliés par une recherche), recherche ; `ShapeTemplateItemViewModel.AddTo` crée la forme du modèle ; dépôt : `DiagramSurface.DragDrop.cs` |
| `Toolbox/LayoutCommand.cs` | optimisation asynchrone (moteur conseillé, ou choisi via `ChooseCommand` → `EngineChoiceRequested`), bilan (`Describe`), enregistrement (`DiagramViewModel.LastOptimization`) et `ReplayCommand` |
| `Replay/*` | relecture : `ReplaySession` (copie du diagramme, `PreviewLayout`), `OptimizationReplayViewModel` (lecteur), `CostChartViewModel` (deux courbes : fautes graves en marches, coût 0–1), `LiveCostCurves` (en direct) ; vues dans `UI.Views/Replay` |
| `Properties/*` | panneaux forme / lien / groupe / plans / nature du diagramme (`DiagramPropertiesViewModel`) |
| `Infrastructure/*` | interfaces des services d’interface (`IDialogService`…), `StatusBarViewModel`, `Labels` |

Tests (`tests/ArchiViewer.Tests`) :

- un dossier par projet testé ;
- `Support/PresentationFixture.cs` : vrais services et faux services d’interface (`FakeDialogService` avec files de
  réponses, `YesNoCancelResult` et `AnalysisHandler`) ; `Support/FakeCodeAnalyzer.cs` : langage d’analyse factice ;
- `Layout/PhysicsLayoutDiagnostics.cs` : inactif sans la variable d’environnement `ARCHIVIEWER_LAYOUT_SVG`.

## Invariants à ne pas casser

- **Écriture** : toute modification passe par `DiagramEditor`. Une action de l’utilisateur produit **une** entrée
  d’historique.
- **Format** : coordonnées ≥ 0, groupe ≥ 2 membres. Un fichier invalide est refusé en entier.
  - **Un seul format**, sans numéro de version ni migration, sans rétrocompatibilité (décision du 2026-12-09).
  - Changer le format : modifier le domaine, le validateur, réécrire `Demo-Plateforme-Reservation.json` (le test
    d’aller-retour exige un JSON identique) et adapter les tests.
- **Onglets** :
  - il y a toujours au moins un onglet ;
  - un `DiagramEditor` et un `DiagramViewModel` par onglet, en transient ;
  - `DiagramAppearance` et la barre d’état sont partagés ;
  - fermer un onglet appelle `Diagram.Release()`.
- **Traitements longs** :
  - ils passent par `DiagramViewModel.RunExclusiveAsync` ;
  - ils travaillent sur une **copie** du document ;
  - le diagramme est grisé et immuable (`IsEditable`), le reste de l’application reste utilisable ;
  - un résultat arrivé après la fermeture de l’onglet est ignoré ;
  - l’avancement est relayé vers le fil de l’interface ; il ne change jamais le résultat d’un moteur.
- **Moteur physique** :
  - déterministe : budget compté en itérations, seul hasard = `DeterministicRandom` à graine fixe (recuit) ;
  - essais évalués en parallèle (`TrialWorkers`) mais parcourus dans l’ordre : le résultat ne dépend pas du nombre de cœurs ;
  - longs déplacements : relocalisations, blocs, recuit, départs globaux (7 départs en tout) ;
  - recherche avec le tracé de recherche (`SearchShapes`), puis affinage et bilan avec le tracé dessiné ;
  - priorités : liens superposés (`LinkFaults.Overlap` : parallèles à moins de 12 px ; règle la plus forte), puis
    chevauchements (formes entre elles, libellé de lien sur une forme, libellés entre eux), puis liens sous une forme,
    puis coût pondéré (croisements ×100, groupes, familles, déplacement) ; enfin dégagement des liens à moins de
    12 px d’une forme (`ClearanceSearch`) puis raccourcissement des liens, chaque forme tirée par ses liens
    (`LinkPullSearch`, `PullSimulation`), sans jamais ajouter de croisement visible ni de liens superposés ;
  - bilan : croisements **visibles** (liens prolongés jusqu’au contour, `CountVisibleCrossings`) ;
  - taille des libellés : `IEdgeLabelMeasurer` (estimation par défaut, `WpfEdgeLabelMeasurer` dans l’application,
    appelé depuis plusieurs fils : pas de `TextBlock`) ;
  - un texte relié à une forme garde exactement son décalage par rapport à elle.

- **Page d’accueil** : tout nouvel onglet l’affiche (`ShowsStartPage`) ; un contenu ou un historique la quitte.
  Enregistrer et exporter y sont désactivés. Fermer le dernier onglet rouvre l’accueil.
- **Analyses** : résultat marqué enregistré ; état mémorisé à la fermeture de l’onglet et à la sortie ; enregistrer en
  JSON retire l’origine. Un état orphelin (plus dans les récents) est supprimé. Les onglets d’analyse sont rouverts
  au démarrage dans leur état mémorisé (`OpenTabs`), sans relancer l’analyse.

- **Diagrammes de dépendances** : aucun cycle (validateur, éditeur, analyse, moteur « arbre »). Un lien fléché ou
  sans flèche : la source dépend de la cible ; double flèche = cycle. Seul l’arbre refuse un dessin avec cycle.
- **Points de passage** (`DiagramEdge.Waypoints`, **0 à 4**, absolus) : vide = tracé automatique (Manhattan : d’un
  centre à l’autre, Z, ou segment droit si la piste ferait moins de 12 px, 1 ou 2 coins ; spline : 1 point). Créés par une
  poignée déplacée (même nombre que le tracé automatique) ou par une mise en page ; l’utilisateur ne peut ni en
  ajouter ni en retirer. Au déplacement des formes (`WaypointMove`, depuis le début du geste ; Manhattan automatique
  figé au début du geste) : intacts sans décalage, suivis si les deux extrémités bougent ; si une seule bouge, piste
  Manhattan en place (repoussée à 24 px), coin voisin qui suit la forme, droit si la piste fait moins de 12 px
  (`MoveLegs`, `ManhattanEdgeRouter.Legs`), spline en proportion ; effacés si le tracé devient impossible. Aucun saut : `ManhattanContinuityTests`. Changer de tracé, d’extrémités, « Réinitialiser » ou l’optimiseur
  physique les efface. L’arbre n’en pose que 2 au plus (`ColumnPlacement`).

- **Liens multi-cibles retirés** (2026-12-09), car ils ne respectaient pas les règles de l’optimiseur. Ne pas
  réintroduire `AdditionalTargetIds` sans revoir l’optimiseur. L’ancien code se trouve avant le commit qui les retire.

## Pièges connus (gain de temps)

- **Fins de ligne** : les sources sont souvent en CRLF. Pour un remplacement multiligne, préférer l’outil Edit.
  Dans un heredoc Python, `\n` dans une chaîne C# devient un vrai saut de ligne : écrire `\\n`.
- **Ajout au `.csproj` et à `.slnx`** : un `perl` qui suppose des LF échoue silencieusement ; utiliser Python ou Edit.
- **Nom ambigu `Geometry`** dans les vues WPF : qualifier `System.Windows.Media.Geometry`.
- **Formulaire d’ouverture** : SendKeys n’atteint pas ArchiViewer si Windows refuse de la mettre au premier plan
  (vérifier `GetForegroundWindow` avant toute frappe). Le dialogue Ouvrir se remplit par `WM_SETTEXT` sur l’`Edit`
  d’identifiant 1148, puis `BM_CLICK` sur le bouton d’identifiant 1 (ses contrôles n’exposent pas les motifs UIA).
- **Captures de l’application** :
  - ne **jamais** utiliser `CopyFromScreen`, qui capture ce qui est au premier plan, éventuellement une autre
    application privée ;
  - utiliser `PrintWindow(hwnd, hdc, 2)` sur la fenêtre d’ArchiViewer ;
  - piloter l’interface par UI Automation : le nom d’un bouton inclut son icône, par exemple
    `"✣   Optimiser le diagramme"`, donc filtrer avec `-like "*Optimiser*"`.
- **Diagramme de démonstration** : `Demo-Plateforme-Reservation.json` (26 formes, 29 liens). Dans l’application, la
  hauteur des textes mesurée par WPF diffère de celle des tests, et les résultats de l’optimiseur aussi.
- **Tests asynchrones** : `await command.ExecuteAsync(null)` (`AsyncRelayCommand`). Un moteur « à porte »
  (`ManualResetEventSlim`) permet d’observer l’état occupé.

## Historique récent (le plus récent en premier)

- **Libellés qui ne se recouvrent pas (2026-12-17)** : au dessin, un libellé qui en recouvrirait un autre glisse le
  long de son lien (`EdgeLabelSpreading` : 0,5 puis 0,35, 0,65… de sa longueur, décalages de l’utilisateur gardés ;
  place sans forme ni autre lien préférée ; `EdgeShapeBuilder` reçoit `IEdgeLabelMeasurer`). L’optimiseur physique
  compte ceux qui se recouvrent encore comme des chevauchements (`LayoutEvaluator.FindLabelPairs`, tracé dessiné
  seulement). Démo : 0 libellé recouvert ; analyses inchangées (sans libellés).

- **Liens superposés (2026-12-17)** : nouveau défaut `LinkFaults.Overlap` (un lien court sur un autre, à moins de
  12 px, sur plus de 8 px, hors des formes communes ; `LayoutEvaluator.CountLinkOverlaps`). Le raccourcissement des
  liens n’en ajoute plus (règle la plus forte, choix de l’utilisateur ; démo : « Administration » ne longe plus
  « Authentification »). Puis **partout** (`LayoutScore.Superposed` avant les chevauchements, bilan « liens
  superposés : a → b ») : démo 18 → 0, liens 39 143 → 34 927 px, 42 s au lieu de 52 ; analyses décalées 41 → 10
  superposés mais +30 % de longueur de liens.

- **Raccourcissement des liens : longs liens pénalisés (2026-12-17)** : gain = baisse du coût des longueurs
  (`LinkPullSearch.LengthCost` : e² / (2 × 160 px), choix de l’utilisateur), ressorts proportionnels à l’excès, image
  réparée avant d’être jugée (`OverlapRemover` : libellés écrasés par une forme poussée). Démo et 8 variantes : liens
  42 666 → 38 678 px ; « Supervision & alertes » vient entre le bus et « API Gateway » ; temps démo 24 → 45 s
  (choix : optimiser le temps), analyses inchangées.

- **Raccourcissement général des liens (2026-12-17)** : le tirage s’étend à toutes les formes (`LinkPullSearch`,
  options `Pull…`) : une forme dont un lien dépasse 160 px est tirée par tous ses liens trop longs, des moins reliées
  aux plus reliées (choix de l’utilisateur) ; gain = baisse de l’excès total de tous les liens (`TotalExcess`), un lien
  peut s’allonger si l’ensemble raccourcit ; saut réservé aux feuilles. Passe déplacée **après** le dégagement (sinon
  des liens trop près restaient). Démo et 8 variantes : liens 46 819 → 42 666 px ; analyses décalées : 41 197 →
  37 100 px ; aucun défaut ajouté ; +5 à 9 % de temps (budget de 240 évaluations gardé).

- **Formes à un seul lien tirées par leur lien (2026-12-17)** : passe de finition de l’optimiseur physique
  (`LinkPullSearch`, avant le dégagement, nouvelle disposition seulement). Une feuille à plus de 160 px de sa voisine
  est tirée comme une sphère molle (`Simulation/PullSimulation` : ressort borné, poussée des formes touchées jusqu’à la
  profondeur illimitée, couloir balayé devant elle, reste figé) ; on garde l’image la plus avancée sans aucun défaut ajouté
  (ni croisement ni recouvrement, choix de l’utilisateur), sinon saut au bord de la voisine en dernier recours
  (`LeafJumpTargets`). Démo : liens des feuilles 2 242 → 1 414 px, le plus long 337 → 194 px. Prévu : tous les liens
  longs.

- **Relecture de l’optimisation (2026-12-16)** : les deux moteurs enregistrent leur calcul (`LayoutRecording` →
  `LayoutTrace`, sans changer le résultat ; physique : image toutes les 25 étapes et à chaque mouvement gardé,
  départs notés avec le tracé de recherche ; arbre : 26 départs, chaque balayage). « ▶ Visualiser l’optimisation »
  rejoue la dernière optimisation sur une copie : animation, graphique à deux courbes superposées (fautes graves en
  marches, coût réduit 0–1 ; choix de l’utilisateur), pistes à cocher pour comparer les départs, ★ et message sur la
  disposition retenue. Courbes en direct sous le voile (physique seulement : `LayoutRecording.Live`,
  `LiveCostCurves`, rafraîchies toutes les 250 ms). Vue de la relecture recadrée à chaque image (`AutoFit`,
  `RequestShowArea`) ou libre (glisser, Ctrl + molette ; copie `IsViewOnly`).

- **Bibliothèques « Structure de code » et « Décisions et pipelines » (2026-12-13)** : objets C# en notes à logo
  (`NoteTemplate` ; logo de 16 px à gauche du titre, `NoteLayout.TitleWidth` ; format inchangé : `Icon` déjà
  permis sur toute forme), logigramme + étapes de pipeline. Choix de l’utilisateur : boîtes à membres, logigramme
  et icônes. Noms de tuiles uniques (test), icône « Nuage » d’Infrastructure renommée « Cloud ».
- **Recette des formes (2026-12-13, lot 5/5, terminé)** : aller-retour JSON / GraphML / CSV de tous les types
  (`AllShapesInterchangeTests`), changement de type par le panneau, documentation (glossaire, prise en main :
  « Ajouter un type de forme »).
- **Sept formes géométriques (2026-12-13, lot 4 sur 5)** : triangle, hexagone, octogone, parallélogramme, cylindre
  (trait du couvercle : `CreateDetails`), document, nuage ; `ProportionalOutline` (tracé seul, ramené au rectangle de
  la forme, polygone aplati) ; **format étendu** (anciens fichiers valides) ; DOT : `triangle`, `hexagon`, `octagon`,
  `parallelogram`, `cylinder`, `tab` (nuage exporté en `ellipse`).
- **Formes unifiées (2026-12-13, lots 1 à 3 sur 5)** : un contour par type de forme (`Geometry/Shapes/Outlines`,
  `ShapeOutlines.For`, rendu par `OutlineVisuals` ; résultats identiques). Formes de base = bibliothèque
  (`BasicShapesLibrary`, `BasicShapeTemplate`, valeurs par défaut dans `DiagramNodeFactory`). Boîte à outils : une
  seule section « Formes », mêmes tuiles pour tout, recherche et glisser-déposer pour les formes de base ; titre =
  nom de la tuile (plus « Étape » / « Décision ») ; anciennes commandes `AddRectangleCommand`… et
  `DiagramEditor.AddNode(type)` retirées (tests : `AddShape`).

- **Croisements mémorisés (2026-12-12)** : `TraceCache` retient le croisement de deux tracés (par paire de lignes)
  et les formes traversées ; points de contrôle en tableau, moins de LINQ sur le tracé. Résultats identiques sur
  11 diagrammes ; physique 15 à 45 % plus rapide (analyse d’ArchiViewer 4,7 → 3,8 s ; graphe de 30 formes 97 → 69 s ;
  splines 22 → 12 s).
- **Essais en parallèle (2026-12-12)** : les recherches de l’optimiseur physique (relocalisations, échanges, blocs,
  recuit par lots spéculatifs) évaluent leurs essais par lots de 6 sur plusieurs fils (`TrialWorkers` : copie du
  modèle, simulation et évaluateur par fil), parcourus dans l’ordre : résultats identiques sur 11 diagrammes.
  Ramasse-miettes serveur dans l’application (+20 Mo au repos ; sans lui, deux fois plus lent). Dénouage par tableau
  des paires. Physique 2 à 4 fois plus rapide (analyse d’ArchiViewer 12 → 4,7 s ; graphe de 30 formes 276 → 97 s).

- **Refactorisation et performances (2026-12-12)** : mesure commune des défauts (`LinkFaults`), poussée commune
  (`SegmentSide`), grands types en partielles, moteur physique en étapes nommées, `docs/technique/flux.md`.
  Arrangement des liens mémorisé (`TraceCache` : tracés essayés sans poignées, croisements hors groupe comptés une
  fois, essais perdants arrêtés tôt) : résultats identiques sur 11 diagrammes, physique 3 à 5 fois plus rapide
  (analyse d’ArchiViewer 41 → 12 s ; graphe de 30 formes 797 → 276 s).

- **Liens trop près d’une forme (2026-12-12)** : marge de 12 px entre un lien et une forme qui n’est pas l’une de ses
  extrémités (`PhysicsLayoutOptions.EdgeShapeClearance`, `Geometry2D.SegmentNearShape`), corrigée par une dernière
  passe de l’optimiseur physique (`Search/ClearanceSearch`), **après les croisements** (choix de l’utilisateur) ;
  croisements visibles (`CountVisibleCrossings`) pour cette passe et le bilan ; bilan « liens trop près d’une forme ».
  Analyse d’ArchiViewer dans l’application : 5 → 0 lien trop près, 10 → 9 croisements visibles.

- **Recette dans l’interface (2026-12-12)** : menus (barre et contextuels) redessinés aux couleurs du thème,
  info-bulles lisibles, bouton « Relier deux formes » actif lisible en sombre, boîte à outils à 215 px, zoom − / +
  autour du centre de la vue, liens cliquables à 6 px de leur trait (`EdgeElement.HitThickness`), canevas étendu
  pour couvrir toute la vue (`CanvasExtent.ForView` : dézoom, recentrage, fenêtre agrandie).

- **Optimiseurs et tracé à la Excalidraw (2026-12-12, étape 3/3)** : l’arbre essaie, lien par lien, le tracé
  Manhattan automatique (`AutomaticRouteChoice`, gardé s’il n’augmente pas le coût ; solution ArchiViewer :
  36 → 29 croisements, 29 liens sur 43 en automatique ; `PortUntangling` gardé). Le physique garde les points
  d’attache fixés, sauf ceux qui nuisent (`AnchorPruning`, `LayoutResult.EdgeAnchors`, `EdgeAnchorPair`).

- **Points d’attache à la Excalidraw (2026-12-12, étape 2/3)** : `DiagramEdge.SourceAnchor` / `TargetAnchor`
  (`EdgeAnchor` : côté et rang, milieu puis tous les 32 px ; **format modifié** : démo et analyses de l’utilisateur
  converties). Points proposés au survol en mode liaison, aimantés à 12 px ; lien créé par clics ou glissement ;
  poignées carrées aux extrémités du lien sélectionné (rattachement à une autre forme, `DiagramEditor.SetEdgeEnd`).
  Tous les tracés ; Manhattan sort par le côté fixé. « Réinitialiser » les efface.
  `DiagramViewModel.Connections.cs`.

- **Chemins Manhattan à la Excalidraw (2026-12-12, étape 1/3)** : un lien Manhattan automatique en faute (sous une
  forme, croisements) prend un autre chemin parmi 16 (côtés de départ et d’arrivée : I, Z, L, U, 3 ou 4 coins), sortie
  droite de 24 px, le moins de coins à défauts égaux ; tracé par défaut inchangé sinon (seuil 24 → 48 px). Chemins
  figés pendant un glissement (`EdgeLayoutMemory`). 4 points de passage au plus. Démo physique : 9 → 0 croisement sur
  24 variantes (125 s). Sortie droite de 24 px partout : poignées, pistes repoussées, formes très proches (chemin
  choisi). Étapes suivantes : points d’attache proposés et enregistrés (format), puis intégration à l’arbre.

- **Dénouage des liens (2026-12-12)** : deux liens écartés sur un même côté qui se croisent échangent leurs places
  (`EdgeEndUntangling`, au dessin : édition et optimiseur physique) ; ordre figé pendant un glissement, dénoué au
  relâchement (`EdgeEndOrders`, `DiagramEditor` : calcul des liens gardé en cache, tous les liens signalés hors
  glissement). Arbre : `PortUntangling` (sans gain mesuré). Démo physique : 12 → 9 croisements sur 24 variantes,
  calcul ≈ 25 % plus long.

- **Points des liens uniformes (2026-12-11)** : `DiagramEdge` n’a plus que `Waypoints` (0 à 3) ; décalages de
  spline, `ManhattanBendCount` et point Manhattan retirés (**format modifié** : démo et analyses de l’utilisateur
  converties). Manhattan automatique vers le centre de la cible, continu (départ vertical s’il y a 24 px
  d’espace en hauteur, d’un centre à l’autre ; droit si la piste ferait moins de 12 px ; plus de L en biais) ;
  ses pistes restent en place quand une seule forme bouge (figées au début du geste), sans saut ; liens Manhattan
  écartés (coins gelés écart compris ; ceux aux coins réglés sont fixes, les autres s’en écartent), pistes séparées
  sans croisement (`ManhattanTrackSpreading`, `EdgeEndOffsets.Track`) ; pistes écartées de 28 px ; point attracteur
  au milieu des côtés : une extrémité y est exactement, ou à 32 px au moins (`EdgeEndSpreading.Attraction`, places 0,
  +32, −32… ; fusion exacte si le côté est court ; poignée d’une jambe attirée de même). Segments toujours horizontaux ou verticaux
  (`ManhattanEdgeRouter.CreateRoute`, `ManhattanOrthogonalityTests`) ; une poignée s’arrête à 12 px d’une forme. Une poignée par segment Manhattan et par point de
  spline (`EdgeEditHandle`, `IEdgeRouter.GetEditHandles` / `DragEditHandle`), « Réinitialiser le tracé » unique ;
  « Nombre d’angles » retiré. Arbre : `ColumnPlacement`, un seul décalage par lien (solution ArchiViewer : 29 → 36
  croisements, plus large, moins haut). Démo physique : 5 croisements sur 24 variantes (6 avant).

- **Extrémités des liens sur le contour réel (2026-12-11)** : tracé de centre à centre (ou à l’aplomb des points
  de passage), coupé au contour réel + 3 px (texte : marge 4 ; icône : cadre logo + titre). Libellé et flèches sur
  le tracé coupé. Liens qui arrivent au même endroit écartés de 16 px (`EdgeEndSpreading`, `BuildAll`, calculé au
  dessin, format inchangé). Optimiseur physique : recherche avec le tracé de recherche (`SearchShapes` : ancien
  calcul, proche de la droite entre centres), puis affinage (4 départs locaux) avec le tracé dessiné. 24 variantes
  de la démo : 6 croisements (10 avant, 34 sans le tracé de recherche) ; démo ≈ 5 s. `SharedEndTolerance` 4 → 8.

- **Import et export (2026-12-10)** : Fichier › Importer (JSON, DOT, GraphML, CSV) ouvre un onglet non enregistré
  (`DiagramEditor.MarkUnsaved`, `DocumentViewModel.ImportedFrom`) ; formes sans position en grille puis optimisées.
  GraphML sans perte ; CSV en un fichier, colonne `type`, sans images. Export DOT : `pos` = centre de la forme.
- **Forme « Icône » (2026-12-10)** : `DiagramShapeKind.Icon`, propriété `Icon` (**format modifié** : démo et fichiers
  de l’utilisateur réécrits avec `"Icon": null`), `IconLayout`, « Couleur du logo » = `BorderColor`. Les modèles
  des bibliothèques créent des icônes (nuances 400). **Ctrl+A** : `DiagramViewModel.SelectAll`.
- **Bibliothèques de formes (2026-12-10)** : projet `ArchiViewer.ShapeLibrary`, section « Bibliothèques » de la boîte
  à outils (recherche, clic, glisser-déposer). `DiagramEditor.AddNode(node, centre, canevas, cascade)` ajoute une
  forme préparée. `AccessibleItemsControl` expose les tuiles à UI Automation.

- **Dette soldée (2026-12-10)** :
  - solution renommée `ArchiViewer.slnx` ;
  - onglets d’analyse rouverts au démarrage (`OpenTabs`, `ActiveTabIndex` remplacent `OpenDocumentPaths`) ;
  - formes d’une analyse à la taille du texte mesuré (`IAnalysisTextMeasurer`, marges − 48 rectangle / − 20 note) ;
  - barre de progression de l’optimisation et évolution des défauts (`LayoutProgress`).

- **Analyse .NET : couleur par dossier de solution** (`SolutionFolderPalette`, option « couleurs ») : une famille
  par dossier de premier niveau, nuance par profondeur (5 niveaux, fond 100→300, contour 300→500).
- **Optimiseur « Arbre de dépendances »** (`ArchiViewer.Layout.Layered`) : nature du diagramme (`Kind`), cycles
  refusés partout pour les dépendances, liens à points de passage, choix du moteur par un menu sous « Optimiser »
  (moteur conseillé marqué), « Nature du diagramme » dans les propriétés. Solution ArchiViewer : 90 → 26 croisements,
  0 lien sous une forme.
- **Analyse .NET : paquets dans la forme de leur projet** (note : projet en titre, paquets en dessous), liens
  Manhattan. **Règle « un fichier, un type »** appliquée à toute la solution.
- **Page d’accueil et analyse dans l’interface** : tuiles (`IStartAction`), 10 récents (clic droit › « Supprimer de
  la liste »), reprise d’une analyse à l’état de sa dernière fermeture, dialogue unique, avertissements en barre d’état.
  `Fichier › Nouveau` ouvre l’accueil.
- **Contrat commun des langages** (`ArchiViewer.Analysis`) : options décrites par le langage.
- **Module d’analyse des solutions .NET** (`ArchiViewer.Analysis.DotNet`) : `.sln` / `.slnx` / projets lus en XML
  direct, diagramme ordinaire en couches.
- **Format unique** : migrations et `Version` retirées, JSON strict (propriétés exigées, inconnues refusées,
  énumérations par leur nom), `FillingStyle` renuméroté à partir de 0, démo réécrite.
- **Forme « Note »** : titre et zone de texte, trait de séparation réglable, hauteur automatique.
- **Optimiseur : libellés des liens** dégagés des formes (démo dans l’application : 11 → 0, ≈ 2,6 s).
- **Optimiseur : longs déplacements** (`RelocationSearch`, `BlockMoveSearch`, `AnnealingSearch`, `Starts/GlobalStarts`) ; démo 4 → 0 croisement, ≈ 1,6 s.
- **Liens multi-cibles retirés** : démo convertie.
- **Bilan d’optimisation** : il montre les chevauchements et liens dégagés.
- **Fermeture de l’application** : confirmation Oui / Non / Annuler pour les diagrammes modifiés.
- **Optimisation en arrière-plan** : voile, anneau animé, bouton Annuler, ⟳ dans l’onglet.
- **Documentation** `docs/` et README à jour.
- **Moteur de mise en page physique** et bouton « Optimiser ».
- **Plus tôt** :
  - retrait du bouton « Dégrouper » du panneau des propriétés ;
  - raccourcis `Ctrl+N` / `Ctrl+S` ;
  - onglets multi-documents ;
  - nettoyage de l’ancien code.

## Pistes ouvertes

Voir `docs/architecture/vision.md`, section « Dette et risques » :

- bibliothèques personnelles (« Enregistrer comme modèle ») : prévues juste après les bibliothèques fournies ;
- export SVG vectoriel (nouvel `IDiagramExporter`, thème clair, fond transparent : choix de l’utilisateur) ;
- autres langages d’analyse (C++, Python…) : un projet `ArchiViewer.Analysis.Xxx` chacun ;
- groupes rapprochés dans l’arbre de dépendances ; repli des étages très larges ;
- optimisation de la sélection seule ;
- conservation des tracés manuels ;
- tests d’interface.
