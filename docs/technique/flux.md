# Flux principaux

Cette page suit les quatre parcours qui traversent toute la solution, de la vue au modèle. Elle sert de carte : pour
chaque parcours, elle dit **qui appelle qui**, **dans quel fichier**, et **quelle page lire ensuite**. Les mots en
italique sont définis dans le [glossaire](glossaire.md).

Un conseil pour suivre un parcours dans le code : partir de la vue (le fichier XAML ou son code-behind), repérer la
commande ou la méthode du ViewModel appelée, puis descendre d’un appel à la fois. Les noms de fichiers ci-dessous
sont donnés à partir de `src/`.

## 1. Modifier le diagramme

Exemple : l’utilisateur fait glisser une forme.

```text
DiagramSurface.Mouse.cs (souris)                                       UI.Views
  → DiagramViewModel.Gestures.cs (geste : début, déplacement, fin)      Presentation
    → DiagramEditor.PreviewMoveNodes() pendant le geste : aperçu, sans historique      Editing
    → DiagramEditor.Commit()         au relâchement : une entrée d’historique
      → ChangeSet → événement Changed (formes et liens touchés)
        → DiagramViewModel.Synchronization.cs (OnEditorChanged)        Presentation
          → NodeViewModel / EdgeViewModel concernés seulement
            → EdgeViewModel lit DiagramEditor.GetEdgeShape → EdgeElement redessine   UI.Views
```

À retenir :

- **Un seul point d’écriture.** Aucun ViewModel ne modifie le document : il appelle `DiagramEditor`, qui vérifie
  les invariants et alimente l’historique. Une action de l’utilisateur produit **une** entrée d’historique.
- **Aperçu puis validation.** Pendant un geste continu, les méthodes `Preview…` modifient le document et préviennent
  la vue, sans historique ; `Commit()` crée l’entrée à la fin.
- **Tracé des liens.** `GetEdgeShape` calcule l’*arrangement* de tous les liens ensemble (`IEdgeShapeBuilder.Arrange`) :
  écartement, dénouage, pistes, choix du chemin Manhattan. Il est gardé en cache tant que le document ne change pas.
  Pendant un glissement, l’ordre et les chemins sont figés (`EdgeLayoutMemory`) pour que rien ne saute ; ils sont
  recalculés au relâchement.
- **Fichiers de l’éditeur** : `DiagramEditor.cs` (document, historique, mécanique commune), puis une partielle par
  thème : `.Nodes.cs`, `.Edges.cs`, `.Dependencies.cs`, `.Layers.cs`.

À lire ensuite : [Édition et historique](edition-historique.md), puis
[Géométrie et rendu](geometrie-rendu.md#larrangement-de-tous-les-liens) pour l’arrangement.

## 2. Optimiser

Exemple : l’utilisateur clique sur « Optimiser le diagramme ».

```text
LayoutCommand (Presentation/Toolbox) : moteur conseillé pour la nature du diagramme, ou choisi dans le menu
  → DiagramViewModel.RunExclusiveAsync (Background.cs)
      diagramme grisé et immuable, bouton Annuler, avancement relayé vers l’interface
    → copie du document → ILayoutEngine.Compute (fil d’arrière-plan)
  → DiagramEditor.ApplyLayout              une entrée d’historique : un Ctrl+Z annule tout
  → LayoutCommand.Describe → barre d’état  bilan : croisements, liens sous une forme, liens trop près…
  → DiagramViewModel.LastOptimization      enregistrement gardé pour « Visualiser l’optimisation »
```

Le moteur travaille sur une **copie** : le document vivant ne change qu’à la fin, dans le fil de l’interface. Un
résultat qui arrive après la fermeture de l’onglet est ignoré.

**Moteur physique** (`Layout.Physics/PhysicsLayoutEngine.cs`, dessins) :

1. `LayoutBaseline.Measure` : note, liens trop près et croisements visibles **avant** optimisation (pour le bilan) ;
2. `SearchStarts` : 7 *départs* en parallèle (`StartSearch.Run`), avec le *tracé de recherche* ;
3. `Refine` : 4 départs locaux repris depuis le meilleur, avec le tracé dessiné ;
4. `AnchorPruning` : les points d’attache fixés par l’utilisateur sont gardés s’ils ne nuisent pas ;
5. `IsWorthApplying` : le résultat n’est appliqué que s’il est nettement meilleur ;
6. `Clear` : dégagement des liens trop près d’une forme (`ClearanceSearch`), puis raccourcissement des liens, chaque
   forme tirée par ses liens (`LinkPullSearch`, `PullSimulation` ; nouvelle disposition seulement), puis positions et
   bilan.

Dans un départ, chaque recherche fait des *essais* (mouvement, stabilisation, note). Les essais sont évalués en
parallèle par `TrialWorkers`, mais relus dans l’ordre : le résultat est le même sur 1 ou 24 cœurs.

**Moteur « Arbre de dépendances »** (`Layout.Layered/LayeredLayoutEngine.cs`, diagrammes de dépendances) : étages,
réduction des croisements, placement horizontal, tracé des liens entre étages.

**Une seule mesure des défauts.** Croisements, liens sous une forme et liens trop près sont mesurés partout par
`LinkFaults` (`Geometry/Edges`) : au dessin, dans l’arbre (`LayoutQuality`) et dans le physique
(`LayoutEvaluator`). Un défaut compté par l’optimiseur est donc un défaut visible à l’écran.

**Enregistrement du calcul** (`Layout/Recording`) : `LayoutCommand` passe `LayoutRecording.Default` à `Compute`. Le
moteur rend une `LayoutTrace` : des *pistes* (un départ, un affinage, la finition), chacune faite d’*images*
(itération, étape, positions, note `LayoutCost`), au plus 60 par piste (`FrameThinning`), et le chemin retenu.
L’enregistrement ne fait que lire : le résultat est le même avec ou sans lui. Le physique note ses départs avec le
tracé de recherche (sa propre mesure, `LayoutTrack.Measure`), le reste avec le tracé dessiné.

**Courbes en direct** : `LayoutRecording.Live` reçoit, pendant le calcul et depuis plusieurs fils, la note de chaque
image dont le moteur connaît déjà la note (`LayoutLivePoint` ; physique seulement, l’arbre ne note ses ordres qu’après
le tracé). `LiveCostCurves` (Presentation/Replay) les accumule et refait le graphique toutes les 250 ms sur le fil de
l’interface ; `DiagramViewModel.LiveCurves` l’expose au voile « occupé » le temps du calcul.

**Relecture** (`Presentation/Replay`) :

```text
LayoutCommand.ReplayCommand → ReplaySession          copie du diagramme d’avant, dans un DiagramViewModel à part
  → OptimizationReplayViewModel                      chemin d’images, minuterie, glissement entre deux images
      → CostChartViewModel                           échelles communes, courbes jusqu’à la position du lecteur
  → DisplayedChanged → DiagramEditor.PreviewLayout   aperçu sans historique
      → AutoFit : DiagramViewModel.RequestShowArea → DiagramSurface.ShowArea (zoom ≤ 100 %, toutes les formes)
  copie en lecture seule (IsViewOnly : mode main, sans menu) ; CanvasShifted décale les images suivantes
Vue : UI.Views/Replay (OptimizationReplayView, CostChartView), par-dessus le diagramme (DocumentHostView)
```

À lire ensuite : [Moteur physique](mise-en-page-physique.md), [Moteur « Arbre »](mise-en-page-arbre.md).

## 3. Ouvrir, enregistrer, exporter, importer

```text
MainWindowViewModel.Files.cs (Ouvrir, Enregistrer, Exporter)                 Presentation
  → IDiagramFileService (DiagramFileService)                                 Persistence
    lecture : JsonDiagramSerializer (JSON strict) → DiagramValidator → document entier ou refus
    écriture : JsonDiagramSerializer → AtomicFileStorage (fichier temporaire puis remplacement)   Storage
  → DocumentFactory : un onglet (DocumentViewModel, DiagramEditor, DiagramViewModel) par document
```

- **Strict** : toutes les propriétés sont exigées, les inconnues refusées. Un fichier invalide est refusé **en
  entier**, avec un message pour l’utilisateur (`InvalidDataException`).
- **Atomique** : une coupure pendant l’écriture ne corrompt jamais le fichier existant.
- **Importer** (`MainWindowViewModel.Import.cs`) passe par `IDiagramImporter` (JSON, DOT, GraphML, CSV) puis ouvre un
  onglet non enregistré ; les formes sans position sont mises en grille puis optimisées.
- **Exporter** passe par `IDiagramExporter` (JSON, DOT, GraphML, CSV) ou, pour le PNG, par `PngDiagramExporter` dans
  l’application.

À lire ensuite : [Fichiers et paramètres](fichiers-parametres.md).

## 4. Analyser du code

```text
Page d’accueil → tuile « Analyser du code » (IStartAction)                   Presentation/Start
  → MainWindowViewModel.Analysis.cs : AnalysisDialogViewModel (langage, chemin, options)
    → ICodeAnalyzer.Analyze dans RunExclusiveAsync → AnalysisResult (diagramme, avertissements)   Analysis.*
  → onglet d’analyse : origine mémorisée, état enregistré à la fermeture (AnalysisSnapshotStore)
```

- Chaque langage est un projet `ArchiViewer.Analysis.Xxx` qui implémente `ICodeAnalyzer` ; seul .NET existe
  aujourd’hui (`Analysis.DotNet`, lecture directe du XML des projets, sans MSBuild).
- Le résultat est un diagramme ordinaire, de nature « Dépendances » (sans cycle).
- Les onglets d’analyse sont rouverts au démarrage dans leur état mémorisé, sans relancer l’analyse.

À lire ensuite : [Analyse des solutions .NET](analyse-solutions.md).
