# Édition, historique et onglets

## Le modèle (`ArchiViewer.Domain`)

Un diagramme est un `DiagramDocument` :

- `Title` ;
- `Kind`, la nature du diagramme : `Drawing` (« Dessin ») ou `Dependencies` (« Dépendances », sans cycle) ;
- `Nodes`, la liste des formes ;
- `Edges`, la liste des liens.

Ce sont de simples classes mutables, clonables (`Clone()`) et sérialisées telles quelles en JSON.

### Les formes (`DiagramNode`)

| Catégorie | Propriétés |
|---|---|
| Identité et position | `Id`, `Title`, `X`, `Y`, `Width`, `Height` (coin supérieur gauche, en pixels du canevas) |
| Type | `Shape` : `Rectangle`, `Ellipse`, `Diamond`, `Text`, `Note`, `Icon`, `Triangle`, `Hexagon`, `Octagon`, `Parallelogram`, `Cylinder`, `Document`, `Cloud` |
| Note | `Body` (zone de texte, conservée si la forme change), `ShowBodySeparator` (trait entre le titre et le texte) |
| Style | `FillColor`, `Filling`, `TextColor` (null = couleur du thème), `BorderColor`, `BorderStyle`, `BorderThickness`, `TextAlignment` |
| Icône | `Icon` : tracé vectoriel du logo dans un carré de 24 × 24 (null pour les autres formes) ; « Couleur du logo » = `BorderColor` |
| Organisation | `LayerOrder` (plan), `GroupId` (null = hors groupe), `ImageData` (image personnalisée, octets) |

### Les liens (`DiagramEdge`)

| Catégorie | Propriétés |
|---|---|
| Extrémités | `SourceId`, `TargetId` (une source et une cible par lien) |
| Apparence | `Label`, `Direction` (trait, flèche, double flèche), `Routing` (`Straight`, `Manhattan`, `Spline`), `StrokeColor`, `StrokeStyle`, `LayerOrder` |
| Ajustements manuels du tracé | points de passage `Waypoints` (0 à 4, coordonnées absolues), points d’attache `SourceAnchor` / `TargetAnchor` (côté et rang), et position du libellé `LabelOffsetAlong/Perpendicular` |

Sans point de passage, le tracé est **automatique** : il est recalculé à chaque déplacement des formes. Déplacer
une poignée fixe les points du tracé (même nombre) ; `ResetRoute()` les efface et revient au tracé automatique.

Un groupe n’est pas un objet. C’est l’ensemble des formes qui partagent le même `GroupId`, et un groupe a toujours
au moins deux membres.

## `DiagramEditor` (`ArchiViewer.Editing`) : le seul point d’écriture

Toute modification du document passe par `DiagramEditor` : ajout, déplacement, style, groupe, lien, plan,
suppression, application d’une mise en page. L’éditeur garantit les invariants du format :

- coordonnées ≥ 0 ;
- pas de lien d’une forme vers elle-même ;
- groupes d’au moins deux formes ;
- hauteur des textes mesurée ;
- plans renumérotés.

```
ViewModel ──appelle──► DiagramEditor.SetFillColor(ids, couleur)
                          │ modifie Document
                          │ note les formes et les liens touchés (ChangeSet)
                          │ enregistre une entrée d’historique
                          ▼
                       événement Changed(DiagramChangedEventArgs : formes, liens, plans, document remplacé)
                          ▼
ViewModel met à jour uniquement les NodeViewModel / EdgeViewModel concernés
```

- **Fichiers.** `DiagramEditor.cs` porte l’état (document, historique, index, cache des tracés) et la mécanique
  commune (`Commit`, levée de `Changed`). Les opérations sont rangées par thème dans des partielles :

  | Fichier | Opérations |
  |---|---|
  | `DiagramEditor.Nodes.cs` | ajout, déplacement, taille, style, titre et texte des formes ; `ApplyLayout` |
  | `DiagramEditor.Edges.cs` | ajout et style des liens, poignées, libellés, points d’attache, `GetEdgeShape` |
  | `DiagramEditor.Dependencies.cs` | nature du diagramme (`TrySetKind`), recherche d’un cycle (`FindCycleWith`) |
  | `DiagramEditor.Layers.cs` | plans : premier plan, arrière-plan, plan donné (`MoveToFront`, `MoveToBack`, `MoveToLayer`) |

- **Gestes continus et aperçus.** Un geste continu (glisser une forme, une poignée ou un libellé) utilise les méthodes
  `Preview…`. Elles modifient le document et lèvent `Changed`, mais n’écrivent rien dans l’historique. À la fin du
  geste, `Commit()` crée **une seule** entrée.
- **Index.** `DiagramIndex` donne en temps constant une forme ou un lien par identifiant, et les liens adjacents à
  une forme. Il est reconstruit après chaque modification de structure.
- **Plans.** `LayerOrdering` place formes et liens dans un même ordre de plans, renuméroté de 0 à n−1.
- **Mesure du texte.** `TextNodeSizing`, via `INodeTextMeasurer` (implémenté en WPF dans App), calcule la hauteur
  des formes « Texte » et des notes à leur largeur.
  - Note : marge, titre (`MeasureHeight`, 14 px semi-gras), espace de séparation (le trait est en son milieu, sa
    place est gardée même masqué), texte (`MeasureBodyHeight`, 12 px), marge.
  - Les constantes sont dans `NoteLayout`, partagée par le calcul et par le dessin (`NodeElement`).
  - `GetNoteBodyTop` donne le haut de la zone de texte : un double-clic plus bas modifie le texte (`BeginBodyEdit`),
    sinon le titre.
  - `SetNodeBody` / `PreviewNodeBody` (fusion des frappes comme pour le titre), `SetBodySeparator`.

## Historique (`DiagramHistory`)

- **Par instantanés.** Chaque entrée est une copie complète du document ; les images sont partagées, pas copiées.
  Le procédé est simple, robuste et sans risque d’oubli : aucune commande n’a d’opération inverse à écrire.
- **Taille.** 100 entrées au plus de chaque côté (`MaximumEntries`).
- **Comparaison.** `Record` ne crée une entrée que si le document a réellement changé.
  `DiagramDocumentComparer` compare les valeurs, pas les références.
- **Fusion de la saisie.** Une saisie de texte qui suit une autre saisie de texte est fusionnée dans la même entrée :
  taper un titre ne crée pas une entrée par caractère. La fusion s’arrête dès qu’une autre opération intervient ou
  que le champ perd le focus.
- **Indicateur de modification.** `IsDirty` compare l’état courant à l’état enregistré (`MarkSaved`). Annuler
  jusqu’à l’état enregistré efface donc l’astérisque de l’onglet. Un diagramme importé n’a pas d’état enregistré
  (`MarkUnsaved`) : il reste « modifié » jusqu’à son premier enregistrement.
- **Optimisation.** `ApplyLayout` (appelée par « Optimiser ») applique les positions, les tracés et les points
  d’attache rendus par le moteur, en une seule entrée : un **Ctrl+Z** annule toute l’optimisation.
  `ApplyNodePositions` en est le raccourci sans tracés.

## ViewModels du diagramme (`ArchiViewer.Presentation`)

- **`DiagramViewModel`** : le canevas d’un document. Une partielle par thème :

  | Fichier | Contenu |
  |---|---|
  | `DiagramViewModel.cs` | collections `Nodes` et `Edges` de `NodeViewModel` / `EdgeViewModel`, sélection (`SelectionState`) |
  | `.Canvas.cs` | zoom, étendue du canevas (`CanvasExtent`, qui couvre toute la vue et s’agrandit près des bords), `RequestRecenter()` que la vue exécute |
  | `.Nodes.cs` | ajout et suppression de formes, sélection (dont Ctrl+A : `SelectAll`), groupes, plans de la sélection |
  | `.Gestures.cs` | déplacement, encadrement, poignées, libellé |
  | `.Connections.cs` | mode liaison : points d’attache proposés, création de lien, extrémités déplaçables |
  | `.ContextMenus.cs` | menus contextuels |
  | `.TitleEditing.cs` | édition du titre et du texte en place |
  | `.Synchronization.cs` | réaction à l’événement `Changed` de l’éditeur |
  | `.Dependencies.cs` | nature du diagramme et cycles |
  | `.Background.cs` | traitements longs (voir plus bas) |
- **`PropertiesViewModel`** : choisit le panneau à afficher (forme, lien, groupe) selon la sélection. Chaque panneau
  lit l’état sélectionné et appelle l’éditeur.
- **`ToolboxViewModel`** : commandes de la boîte à outils. **`LayoutCommand`** est une `AsyncRelayCommand` :
  1. elle demande au catalogue le moteur **conseillé** pour la nature du diagramme (`RecommendedFor`), ou utilise
     celui choisi dans le menu sous le bouton (`ChooseCommand`) ;
  2. elle l’exécute **en arrière-plan** sur une copie du document, via `DiagramViewModel.RunExclusiveAsync` ;
  3. elle applique les positions en une seule entrée d’historique, sauf si le calcul a été annulé ou si l’onglet a
     été fermé (`IsReleased`) ;
  4. elle demande un recentrage et rédige le bilan (`LayoutCommand.Describe`).

## Traitements en arrière-plan (`DiagramViewModel.Background.cs`)

`RunExclusiveAsync(titre, travail)` exécute `travail(jeton)` par `Task.Run`, hors du fil de l’interface. La suite
après `await` revient sur le fil de l’interface, grâce au `SynchronizationContext` de WPF.

Une surcharge `RunExclusiveAsync(titre, (jeton, avancement) => …)` donne au travail un `IProgress<BusyProgress>`
(part effectuée de 0 à 1, ou null si elle est inconnue, et une ligne de détail). `BusyProgressReporter` relaie
chaque avancement vers le fil de l’interface, dans l’ordre ; un avancement qui arrive après la fin du travail est
ignoré. Le diagramme expose `BusyFraction`, `IsBusyProgressIndeterminate` et `BusyDetail`. L’optimisation traduit
l’avancement du moteur (`LayoutProgressReporter`) ; l’analyse n’en publie pas : sa barre reste indéterminée.

- **Pendant le travail**, `IsBusy` est vrai et `IsEditable` est faux. `BusyTitle` donne le nom affiché.
  `CancelBackgroundWorkCommand` annule via un `CancellationTokenSource`. Un seul travail à la fois par diagramme.
- **Immuabilité** :
  - côté vue, la surface, la boîte à outils et le panneau des propriétés sont liés à `IsEditable` ;
  - côté coquille, `Undo`/`Redo` (`CanExecute`) et la touche Suppr tiennent compte de `IsBusy` ;
  - **règle** : le travail ne reçoit qu’une **copie** du document et ne touche jamais au document vivant.
- **Fermeture** : `Release()` (onglet fermé) annule le travail et met `IsReleased` à vrai. Le résultat qui arrive
  ensuite est ignoré.
- **Affichage** : `DocumentHostView` superpose au canevas un voile, un anneau animé, le nom du traitement, une
  barre de progression (indéterminée sans avancement), la ligne de détail et un bouton **Annuler**. L’onglet
  affiche ⟳.
- **Réutilisation** : tout futur traitement long (import, export lourd, analyse) doit passer par
  `RunExclusiveAsync` pour bénéficier du même comportement.

## Onglets (plusieurs documents)

Chaque onglet est un `DocumentViewModel`, créé par `IDocumentFactory`. Il possède :

- son `DiagramViewModel`, qui possède son `DiagramEditor` et donc son historique ;
- son `PropertiesViewModel` et son `ToolboxViewModel`.

Rien n’est partagé entre onglets, sauf `DiagramAppearance` (thème, police, grille) et la barre d’état.

`MainWindowViewModel` :

- **Collection d’onglets.** Gère `Documents` et `ActiveDocument`. Il y a toujours au moins un onglet.
- **Nouveau** (Ctrl+N) : insère un onglet juste après l’onglet actif.
- **Ouvrir** :
  - active l’onglet si le fichier est déjà ouvert (chemin complet, casse ignorée) ;
  - sinon, remplace l’onglet actif s’il est vierge (`IsPristine`), ou crée un nouvel onglet.
- **Enregistrer** (Ctrl+S) : écrit dans `FilePath`, ou demande un chemin pour un nouveau document.
- **Quitter l’application** : `ConfirmShutdown()` est appelée par l’événement `Closing` de la fenêtre.
  - S’il y a des documents modifiés, une seule question Oui / Non / Annuler (`IDialogService.AskYesNoCancel`) les
    liste.
  - **Oui** active puis enregistre chacun d’eux (`Save(document)`). Un enregistrement abandonné ou en échec annule
    la fermeture.
  - Si l’application se ferme, les traitements en arrière-plan sont annulés.
- **Fermer** : demande confirmation si le document est modifié, puis appelle `DiagramViewModel.Release()`. Cette
  méthode coupe les abonnements à l’apparence partagée et arrête les minuteries ; sans elle, l’onglet fermé
  resterait en mémoire.
- **Persistance des onglets** : `UserSettings.OpenTabs` (diagrammes et analyses, dans l’ordre des onglets),
  `ActiveTabIndex` et `LastDocumentPath`, mis à jour à chaque ouverture, analyse, enregistrement et fermeture, et à
  la sortie. `Initialize()` les relit au démarrage : un diagramme est rouvert depuis son fichier, une analyse dans
  son état mémorisé, sans être relancée. Un état disparu est signalé dans la barre d’état et l’onglet est ignoré.
  Les onglets vierges ou sur la page d’accueil ne sont pas mémorisés.
- **Placement de la barre** : `TabPlacement` (Top, Left, Right), appliqué par `DocumentHostView`.

Côté vue, `DocumentHostView` affiche :

- **la barre d’onglets** : un `ListBox` stylé, dont le `DockPanel.Dock` suit le placement choisi ;
- **une `DiagramSurface` par document**, empilées dans une même grille. Seule celle de l’onglet actif est
  visible. Le zoom et le défilement de chaque onglet sont donc conservés.

Un onglet masqué n’a pas de taille : son recentrage est différé jusqu’à ce qu’il redevienne visible.
`DiagramSurface.FindFor(diagram)` retrouve la surface d’un document, ce qui sert à l’export PNG.
