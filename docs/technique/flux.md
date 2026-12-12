# Flux principaux

Cette page suit les quatre parcours qui traversent toute la solution, de la vue au modèle. Elle sert de carte : les
détails de chaque étape sont dans les pages citées.

## Modifier le diagramme

Toute modification passe par `DiagramEditor` (voir [Édition et historique](edition-historique.md)).

```text
DiagramSurface (souris, clavier)
  → DiagramViewModel (geste : Gestures, Connections, Nodes)
    → DiagramEditor.Preview…()          aperçu pendant le geste, sans historique
    → DiagramEditor.Commit() / Set…()   une entrée d’historique par action
      → ChangeSet → événement Changed (formes et liens touchés)
        → DiagramViewModel.OnEditorChanged (Synchronization) → NodeViewModel / EdgeViewModel
          → EdgeViewModel lit DiagramEditor.GetEdgeShape → EdgeElement dessine
```

- **Tracé des liens** : `GetEdgeShape` calcule tous les liens ensemble (`IEdgeShapeBuilder.Arrange` : écartement,
  dénouage, choix du chemin Manhattan, pistes), gardés en cache tant que le document ne change pas. Pendant un
  glissement, l’ordre et les chemins sont figés (`EdgeLayoutMemory`) ; ils sont recalculés au relâchement.
- **Fichiers** : `DiagramEditor.cs` (document, historique, mécanique), `.Nodes.cs`, `.Edges.cs`, `.Dependencies.cs`,
  `.Layers.cs`.

## Optimiser

```text
LayoutCommand (bouton « Optimiser », moteur conseillé ou choisi)
  → DiagramViewModel.RunExclusiveAsync      diagramme grisé, annulable, avancement relayé
    → copie du document → ILayoutEngine.Compute (fil d’arrière-plan)
  → DiagramEditor.ApplyLayout              une entrée d’historique
  → LayoutCommand.Describe → barre d’état
```

Moteur physique (`PhysicsLayoutEngine.Compute`, voir [Moteur physique](mise-en-page-physique.md)) :

1. `LayoutBaseline.Measure` : note, liens trop près et croisements visibles de départ ;
2. `SearchStarts` : 7 départs en parallèle (`StartSearch.Run`), tracé de recherche ;
3. `Refine` : 4 départs locaux depuis le meilleur, tracé dessiné ;
4. `AnchorPruning` : points d’attache fixés gardés s’ils ne nuisent pas ;
5. `Clear` : dégagement des liens trop près d’une forme (`ClearanceSearch`), puis résultat et bilan.

Les défauts (croisements, lien sous une forme, lien trop près) sont mesurés partout par `LinkFaults`
(`ArchiViewer.Geometry`) : au dessin (choix du chemin Manhattan, dénouage), dans l’arbre (`LayoutQuality`) et dans le
physique (`LayoutEvaluator`).

## Ouvrir, enregistrer, exporter

```text
MainWindowViewModel.Files (Ouvrir, Enregistrer, Exporter)
  → IDiagramFileService (DiagramFileService)
    → JsonDiagramSerializer (JSON strict) → DiagramValidator → document entier ou refus
    → AtomicFileStorage (écriture atomique)
  → DocumentFactory : un onglet (DiagramEditor + DiagramViewModel) par document
```

Importer (`MainWindowViewModel.Import`) passe par `IDiagramImporter` puis ouvre un onglet non enregistré ; exporter
passe par `IDiagramExporter`. Voir [Fichiers et paramètres](fichiers-parametres.md).

## Analyser du code

```text
Page d’accueil → tuile « Analyser du code » (IStartAction)
  → MainWindowViewModel.Analysis : AnalysisDialogViewModel (langage, options)
    → ICodeAnalyzer.Analyze dans RunExclusiveAsync → AnalysisResult (diagramme, avertissements)
  → onglet d’analyse (origine mémorisée, état enregistré à la fermeture : AnalysisSnapshotStore)
```

Voir [Analyse des solutions .NET](analyse-solutions.md).
