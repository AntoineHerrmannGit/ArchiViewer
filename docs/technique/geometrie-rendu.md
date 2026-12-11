# Géométrie et rendu

## `ArchiViewer.Geometry` : la géométrie sans WPF

Toute la géométrie est calculée dans ce projet, avec ses propres primitives : `Point2D`, `Vector2D`, `Size2D`,
`Rect2D`. Il ne dépend pas de WPF. Trois composants l’utilisent :

| Composant | Ce qu’il en fait |
|---|---|
| l’éditeur | déplacements de poignées |
| la vue | conversion en `System.Windows.Media.Geometry` par `WpfGeometry` |
| le moteur de mise en page | évaluation des croisements et des liens sous une forme |

Le dessin et l’évaluation utilisent donc **exactement** le même tracé.

### Formes

`NodeGeometry` et `ShapeOutlines` calculent le contour dessiné de chaque type de forme : rectangle arrondi, ellipse,
losange arrondi.

`NodeOutline` dit si un point est à l’intérieur du **contour où s’arrêtent les liens**, c’est-à-dire le contour réel
élargi d’un petit écart (`ArrowGap` = 3 px) pour que la pointe de flèche ne touche pas le trait :

| Forme | Contour des liens |
|---|---|
| rectangle, note | rectangle aux coins arrondis (rayon 14), comme le dessin |
| ellipse | ellipse |
| losange | losange arrondi (contour échantillonné près des sommets, test direct ailleurs) |
| texte | cadre du texte, plus une marge de 4 px (`TextMargin`) |
| icône | cadre du logo et du titre |

Pour une droite, `NodeOutline.LineExit` calcule la sortie exactement (ellipse, cadres, arrondis), ce qui garde
l’optimiseur rapide.

### Tracés de liens

Le tracé d’un lien dépend de son `Routing`. Chaque type de tracé est une stratégie `IEdgeRouter`, enregistrée dans
le catalogue `IEdgeRouterCatalog` :

| Routeur | Tracé automatique | Poignées |
|---|---|---|
| `StraightEdgeRouter` | segment droit entre les deux centres | — |
| `ManhattanEdgeRouter` | formes l’une au-dessus de l’autre (ou côte à côte) : deux coins, segment du milieu au milieu de l’espace qui les sépare ; en biais : un coin, dans la direction dominante | une par segment visible ; elle le déplace perpendiculairement ; un segment relié à une forme reste en face d’elle, à 8 px de ses coins |
| `SplineEdgeRouter` | un point, au milieu des extrémités (courbe droite) ; la courbe passe par ses points (une Bézier pour un point, Catmull-Rom au-delà) | une par point |

**Points de passage** (`DiagramEdge.Waypoints`, 0 à 3). Vide : le tracé est automatique (`IEdgeRouter.GetWaypoints`
le calcule). Sinon le routeur suit les points du lien : coins d’un tracé Manhattan, points d’une spline. Déplacer une
poignée (`IEdgeRouter.DragEditHandle`) renvoie les points du tracé, en même nombre : l’utilisateur ne peut ni en
ajouter ni en retirer. « Réinitialiser » les efface. Les poignées (`EdgeEditHandle` : indice et position) sont
dans `EdgeShape.EditHandles`.

**Extrémités sur le contour réel.** Le routeur trace le lien d’un centre à l’autre. Avec des points de passage, le
départ et l’arrivée sont, à l’intérieur de la forme, à l’aplomb du premier et du dernier point (`NodeGeometry
.GetInnerAttachment`) : le dernier segment reste perpendiculaire au côté. `EdgeClipping` coupe ensuite ce tracé là
où il sort du contour de la source et là où il entre dans celui de la cible (dichotomie pour les courbes, De
Casteljau pour garder des segments de Bézier). Si les deux formes se chevauchent au point que ces deux endroits
s’inversent, le tracé reste entier. Les flèches et le libellé se calculent sur le tracé coupé ; la poignée
d’ajustement reste sur le tracé complet.

**Liens écartés** (`EdgeEndSpreading`). Comme un dessinateur, chaque lien vise le centre autant que possible, mais
deux extrémités à moins de 16 px l’une de l’autre sur une même forme (liens parallèles, liens Manhattan qui arrivent
au milieu du même côté) sont réparties de part et d’autre, perpendiculairement à leur direction d’arrivée. Le point
visé est décalé (`EdgeEndOffsets`), puis le tracé recalculé : un lien Manhattan arrive toujours à angle droit.
L’ordre suit la position de l’autre forme, pour ne pas croiser les liens près de la forme, et le même sens est pris
aux deux bouts : deux liens entre les mêmes formes restent parallèles. L’écart se resserre si le côté est court, sans
approcher le coin arrondi à moins de 16 px. Les extrémités raccordées à un point de passage ne bougent pas.

Cet écartement dépend de tous les liens d’une forme : `IEdgeShapeBuilder.BuildAll` calcule plusieurs liens à la fois
(premier calcul sans décalage, puis recalcul des liens écartés). L’éditeur (`DiagramEditor.GetEdgeShape`) lui passe
les liens des deux formes du lien, et signale à la vue les autres liens de ces formes quand un lien change.

**Tracé de recherche** (`SearchShapes`, `SearchEdgeShapeBuilder`). L’optimiseur physique cherche d’abord avec
l’ancien calcul (extrémités sur le rectangle englobant, `BoundingBoxAttachment`), plus proche de la droite entre
les centres sur laquelle raisonnent ses heuristiques, puis affine avec le tracé dessiné
(voir `mise-en-page-physique.md`).

`EdgeShapeBuilder` (`IEdgeShapeBuilder`) assemble le tracé complet d’un lien, l’`EdgeShape` :

- les figures, c’est-à-dire des listes de segments (droits ou Bézier cubiques) ;
- les pointes de flèche (`ArrowHead`) ;
- la position du libellé.

Un lien relie toujours **une** source à **une** cible : l’`EdgeShape` contient une figure, une flèche de départ et
une flèche d’arrivée.

L’apparence du libellé (police 11, marges 4 × 2, largeur maximale 220) est définie une seule fois, dans
`EdgeLabelStyle` ; `EdgeElement` l’affiche avec ces valeurs. `IEdgeLabelMeasurer` donne la taille de son cadre :
une estimation par défaut (`EstimatedEdgeLabelMeasurer`), remplacée dans l’application par une mesure WPF exacte
(`WpfEdgeLabelMeasurer`). L’optimiseur s’en sert pour qu’aucun libellé ne recouvre une forme.

`BezierMath` et `PolylineMath`
calculent les points, les longueurs, les tangentes, le point le plus proche et l’échantillonnage.

**Ajouter un tracé de lien** demande quatre étapes :

1. ajouter une valeur à `EdgeRouting` ;
2. implémenter `IEdgeRouter` ;
3. l’enregistrer dans `AddArchiViewerGeometry()` ;
4. accepter la nouvelle valeur dans le validateur, qui vérifie `Enum.IsDefined`.

## Rendu WPF (`UI.Controls`, `UI.Views`)

- **`DiagramSurface`** (UserControl) contient :
  - un `ScrollViewer`, qui gère le zoom, le défilement et le recentrage ;
  - un `ItemsControl` lié à `DiagramViewModel.Items`, dont le panneau est un `Canvas`.
- **Placement des éléments.** Chaque élément est placé par `Canvas.Left`/`Canvas.Top`, et son plan par
  `Panel.ZIndex`, lié à `LayerOrder`. Des `DataTemplate` choisissent l’élément à créer :
  - `NodeElement` (un `Grid`) pour un `NodeViewModel` ;
  - `EdgeElement` (un `Canvas`) pour un `EdgeViewModel`.

  Chaque élément se redessine seul quand son ViewModel signale un changement.
- **`DiagramView`** : définit des propriétés attachées héritées, à savoir le ViewModel du canevas et le curseur des
  formes, dont les éléments ont besoin.
- **`DiagramBrushes`** (UI.Controls) : traduit couleurs et styles du domaine en pinceaux WPF, y compris les
  hachures et l’aquarelle.
- **Thèmes** :
  - `ThemeResources` (UI.Controls) écrit les pinceaux du thème clair ou sombre, et la grille de 24 px, dans les
    ressources de l’application ;
  - `WpfThemeService` (App) l’appelle ;
  - les vues utilisent `DynamicResource` et suivent donc le thème sans rechargement ;
  - les couleurs de texte « automatiques » suivent le thème.
- **`ImageCache`** : décode une fois chaque image personnalisée et la fige.

## Export PNG

`PngDiagramExporter` (dans App) :

1. retrouve la `DiagramSurface` du document à exporter (`DiagramSurface.FindFor`) ;
2. rend **tout** le diagramme, y compris hors écran (`DiagramSurface.RenderForExport()`) ;
3. écrit le fichier par `IFileStorage`, donc de façon atomique.

L’export JSON et l’export DOT ne dépendent pas de WPF : ils vivent dans Persistence.
