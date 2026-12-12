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
| `ManhattanEdgeRouter` | relie les centres des deux formes et varie continûment avec leur position : s’il y a au moins 48 px d’espace en hauteur (deux sorties de 24 px), départ vertical à l’aplomb du centre de la source, piste horizontale au milieu de l’espace, arrivée verticale à l’aplomb du centre de la cible ; sinon de même à l’horizontale ; un coin si les formes se chevauchent. Une piste de moins de 12 px rend le lien droit, à mi-chemin des deux centres (`ManhattanEdgeRouter.Legs`) | une par segment visible ; elle le déplace perpendiculairement ; un segment relié à une forme reste en face d’elle, à 8 px de ses coins, attiré par le milieu de son côté (sur lui, ou à 32 px au moins) |
| `SplineEdgeRouter` | un point, au milieu des extrémités (courbe droite) ; la courbe passe par ses points (une Bézier pour un point, Catmull-Rom au-delà) | une par point |

**Points de passage** (`DiagramEdge.Waypoints`, 0 à 4). Vide : le tracé est automatique (`IEdgeRouter.GetWaypoints`
le calcule). Sinon le routeur suit les points du lien : coins d’un tracé Manhattan, points d’une spline. Déplacer une
poignée (`IEdgeRouter.DragEditHandle`) renvoie les points du tracé, en même nombre : l’utilisateur ne peut ni en
ajouter ni en retirer. « Réinitialiser » les efface. Les poignées (`EdgeEditHandle` : indice et position) sont
dans `EdgeShape.EditHandles`.

**Manhattan toujours orthogonal** (`ManhattanEdgeRouter.CreateRoute`). Le départ et l’arrivée rejoignent à angle
droit le premier et le dernier coin : à leur verticale si le coin est au-dessus ou en dessous de la forme, à leur
horizontale s’il est à côté. Des coins réglés qu’on ne peut plus rejoindre ainsi cèdent la place au tracé
automatique ; en dernier recours, un seul coin relie les centres. Une poignée ne déplace un segment que tant que les
coins restent hors des formes et que les segments reliés aux formes gardent 24 px au moins (la sortie droite) ; au-delà, le segment
s’arrête à cette limite. `ManhattanOrthogonalityTests` le vérifie sur plus d’un millier de positions.

**Longueurs minimales** : sortie droite d’une forme 24 px (`ManhattanPaths.ExitLength`), pour les chemins choisis,
les poignées, les pistes écartées et les pistes repoussées pendant un glissement ; segment du milieu 12 px (en dessous,
le lien devient droit) ; extrémité à 3 px du contour ; 32 px entre deux points d’attache d’un côté.

**Points d’attache fixés** (`DiagramEdge.SourceAnchor` / `TargetAnchor`, `EdgeAnchorGeometry`, `AnchoredRoutes`).
Un point d’attache est un côté et un rang (0 au milieu, ± 1 tous les 32 px, à 16 px au moins des coins ; rang ramené
sur le côté si la forme rétrécit). Sa position est là où l’aplomb du rang, parti de l’intérieur, franchit le contour
réel (écart de 3 px compris). Un lien droit ou spline part exactement de ce point (pas de découpe). Un lien Manhattan
vise l’aplomb du rang et sort par le côté du point : sans coins réglés, son chemin est pris parmi ceux qui partent de ces
côtés (le moins de coins, puis le plus court ; `ManhattanPathChoice` ne propose que ceux-là), et le segment relié au
point n’a pas de poignée. Une extrémité fixée est fixe pour l’écartement : les autres s’en écartent de 32 px. À la
souris (`DiagramViewModel.Connections`) : points proposés au survol en mode liaison, aimantés à 12 px, lien créé par
clics ou par glissement, extrémités du lien sélectionné déplaçables (`DiagramEditor.SetEdgeEnd`, une entrée
d’historique, cycle refusé). « Réinitialiser le tracé » et changer d’extrémité les effacent. Les optimiseurs
(`ApplyLayout`, `LayoutResult.EdgeAnchors`) : le physique garde ceux qui ne nuisent pas (`AnchorPruning`), l’arbre les
efface.

**Chemins des liens Manhattan automatiques** (`ManhattanPaths`, `ManhattanPathChoice`), à la manière des flèches
coudées d’Excalidraw. Un chemin est défini par son côté de départ et son côté d’arrivée (`ManhattanPath`, 16
possibilités) ; chaque chemin sort tout droit de sa forme sur 24 px au moins (`ManhattanPaths.ExitLength`), garde ses
jambes à l’aplomb des points visés et ne repasse pas par les deux formes :

| Côtés | Chemin |
|---|---|
| opposés, qui se font face avec deux sorties de place | Z, piste au milieu de l’espace (I si elle ferait moins de 12 px) |
| opposés, sans assez d’espace | quatre coins, par le couloir le plus court (entre les formes ou autour) |
| perpendiculaires | L (un coin, à la croisée des aplombs) si le coin est au-delà des deux sorties, sinon trois coins |
| identiques | U, au-delà de la forme la plus avancée |

Le tracé par défaut reste la règle d’avant (départ vertical s’il y a 48 px de hauteur, soit deux sorties, sinon
horizontal). Au dessin, après l’écartement, le dénouage et les pistes, un lien Manhattan automatique qui passe sous
une forme ou croise d’autres liens essaie les autres chemins ; le meilleur est gardé s’il réduit ses défauts (formes
traversées, puis croisements), à défauts égaux le moins de coins, puis le plus court. Un lien dont le premier ou le
dernier coin est à moins de 24 px de sa forme (formes très proches) prend aussi le meilleur chemin qui respecte la
sortie, s’il n’ajoute aucun défaut. Sinon, le tracé par défaut reste. Trois tours au plus ; si un chemin change, l’écartement est refait. Le choix tient compte de toutes les formes du
diagramme (`IEdgeShapeBuilder.Arrange`, paramètre `obstacles`). Le chemin choisi est porté par
`EdgeEndOffsets.Path` : le format ne change pas. Seuls les Z ont une piste séparée par `ManhattanTrackSpreading`.

**Déplacement des formes** (`Editing/Routes/WaypointMove`). Au début du geste, les coins d’un lien Manhattan
automatique sont figés (`WaypointMove.Automatic`, identiques au tracé affiché : rien ne saute au premier mouvement).
Quand une seule extrémité bouge :

- la piste (segment du milieu) reste en place ; elle n’est repoussée que si la forme vient à moins de 24 px d’elle,
  sans jamais traverser l’autre forme ;
- le coin voisin de la forme déplacée la suit le long de la piste : le lien vise toujours le même point d’elle ;
- un segment droit ou un Z (`MoveLegs`) : chaque jambe suit sa forme (celles d’un segment droit partent de lui,
  pour garder l’écart avec les autres liens) ; dès que la piste ferait moins de 12 px, le lien devient droit, à mi-chemin des deux jambes, puis
  redevient un Z quand elles s’écartent (les jambes se recalent alors de 6 px au plus) ;
- si le tracé n’est plus possible, le lien revient au tracé automatique (un changement de sens, quand les formes
  passent côte à côte, est le seul saut).

Quand les deux extrémités bougent, tout le tracé suit. En spline, un point suit en proportion de sa place le long du
lien. `ManhattanContinuityTests` fait glisser une forme par pas de 2 px et vérifie qu’aucune image ne saute.

**Extrémités sur le contour réel.** Le routeur trace le lien d’un centre à l’autre. Avec des points de passage, le
départ et l’arrivée sont, à l’intérieur de la forme, à l’aplomb du premier et du dernier point (`NodeGeometry
.GetInnerAttachment`) : le dernier segment reste perpendiculaire au côté. `EdgeClipping` coupe ensuite ce tracé là
où il sort du contour de la source et là où il entre dans celui de la cible (dichotomie pour les courbes, De
Casteljau pour garder des segments de Bézier). Si les deux formes se chevauchent au point que ces deux endroits
s’inversent, le tracé reste entier. Les flèches et le libellé se calculent sur le tracé coupé ; la poignée
d’ajustement reste sur le tracé complet.

**Liens écartés, point attracteur** (`EdgeEndSpreading`). Le centre visé (pour un lien Manhattan, le milieu du côté)
attire les extrémités : une extrémité est exactement sur lui, ou à 32 px au moins de lui et des autres
(`EdgeEndSpreading.Attraction`). Deux extrémités à moins de 32 px l’une de l’autre sur une même forme sont
réparties, perpendiculairement à leur direction d’arrivée, sur les places prises dans l’ordre 0, +32, −32, +64, −64…,
tant qu’elles restent sur la forme (à 16 px de ses coins) ; elles y sont rangées dans l’ordre de leur autre forme,
pour ne pas se croiser. S’il n’y a pas assez de places (côté court), les dernières se confondent exactement sur la
place la plus proche du point attracteur, plutôt que d’arriver presque au même endroit. Le point visé est décalé
(`EdgeEndOffsets`), puis le tracé recalculé. Un lien Manhattan automatique est écarté comme les autres ; au début d’un déplacement, ses coins sont
figés tels qu’ils sont dessinés, écart compris (`WaypointMove.Automatic` avec les décalages de `GetEdgeShape`). Un lien
Manhattan aux coins réglés ne bouge pas : ses extrémités sont fixes, et les autres liens du groupe prennent, dans le
même ordre, les places à 32 px au moins d’elles. Comme la règle est la même avec ou sans extrémité fixe, quand on
déplace une forme, les autres liens restent où ils étaient. Une jambe déplacée par sa poignée est attirée de même :
le milieu du côté à moins de 16 px de lui, 32 px entre 16 et 32.

**Dénouage** (`EdgeEndUntangling`, entre l’écartement et les pistes). L’ordre de l’autre forme ne suffit pas
toujours : deux liens écartés sur un même côté peuvent se croiser « en X » (une spline et un Manhattan entre deux
formes, deux liens Manhattan qui arrivent sur une forme depuis des hauteurs différentes). Pour chaque groupe
d’extrémités écartées (`SpreadCluster`), les mêmes places sont essayées dans un autre ordre (toutes les permutations
jusqu’à 5 extrémités, les échanges de voisines au-delà) ; seuls les liens du groupe sont retracés, et l’ordre est
gardé s’il retire des croisements, comptés comme les optimiseurs (une fois par paire, hors des formes communes). À
égalité, l’ordre ordinaire reste. Trois tours au plus : un échange peut en permettre un autre. Les extrémités fixes
ne sont pas concernées.

**Mémoire figée pendant un glissement** (`EdgeLayoutMemory`). `IEdgeShapeBuilder.Arrange` rend, avec les formes,
l’ordre des extrémités de chaque groupe et les chemins choisis. Au début d’un déplacement de formes ou d’une poignée,
l’éditeur les mémorise ; pendant le geste, un groupe dont les extrémités étaient toutes dans un même groupe garde cet
ordre, et chaque lien son chemin, sans dénouage ni choix, donc sans saut (quitte à se croiser un instant). Un lien
dont une forme bouge reçoit, comme avant, les coins de son chemin (un L garde son coin, qui suit la forme le long de
sa piste). La mémoire est libérée au premier enregistrement (relâchement), et tous les liens sont redessinés.

**Pistes séparées** (`ManhattanTrackSpreading`, après l’écartement des extrémités). Des liens Manhattan en Z qui
partagent une forme, dont les pistes sont dans le même sens, à moins de 28 px l’une de l’autre et sur une partie
commune, se superposeraient. Comme dans l’arbre de dépendances, chacun reçoit sa propre piste, à 28 px de ses
voisines (moins si l’espace entre les formes est court, la piste restant à 24 px des formes). L’ordre est celui qui
donne le moins de croisements dans le groupe (toutes les permutations jusqu’à 5 liens), puis le plus près du milieu.
Une piste réglée est fixe : les autres prennent des places libres, deux de plus que nécessaire étant proposées pour
qu’elles puissent la contourner plutôt que la croiser. Le décalage est `EdgeEndOffsets.Track` ; `GetEdgeShape`
calcule tous les liens du document, pour que les coins gelés au début d’un déplacement soient ceux du dessin. Un lien
qui commence ou cesse de partager une piste fait se décaler ses voisines d’un demi-écart.
L’ordre suit la position de l’autre forme, pour ne pas croiser les liens près de la forme, et le même sens est pris
aux deux bouts : deux liens entre les mêmes formes restent parallèles. L’écart se resserre si le côté est court, sans
approcher le coin arrondi à moins de 16 px. Les extrémités raccordées à un point de passage ne bougent pas.

Cet écartement dépend de tous les liens d’une forme : `IEdgeShapeBuilder.BuildAll` calcule plusieurs liens à la fois
(premier calcul sans décalage, puis recalcul des liens écartés). L’éditeur (`DiagramEditor.GetEdgeShape`) calcule
tous les liens du document, et garde ce calcul tant qu’aucune modification n’est en attente. Quand un lien change,
il signale à la vue tous les liens : le dénouage d’une forme dépend des liens qui croisent les siens. Pendant un
glissement, l’ordre étant figé, il ne signale que les autres liens des deux formes du lien.

**Coût d’un arrangement** (`TraceCache`, 2026-12-12). Pendant un arrangement, les formes ne bougent pas : le tracé
d’un lien ne dépend que de ses décalages, qui ne prennent que quelques valeurs, alors que l’écartement, le dénouage
(jusqu’à 120 ordres par groupe) et le choix du chemin (15 chemins par lien) les essaient des milliers de fois. Les
tracés sont donc calculés une fois par arrangement, avec leur ligne brisée et leur rectangle englobant, et **sans
poignées d’édition** (la moitié du coût d’un tracé Manhattan) ; seuls les tracés retenus sont recalculés en entier à
la fin. Le dénouage compte une seule fois les croisements d’un tracé de membre avec les liens hors du groupe ; le
choix du chemin arrête de compter les défauts d’un essai dès qu’il ne peut plus battre le meilleur ni être gardé ;
un lien ou un groupe déjà essayé depuis le dernier changement n’est pas réessayé. Le cache mémorise aussi, par
paire de lignes (comparées par identité), le croisement de deux tracés dès qu’ils ont plus de quatre paires de segments,
et le nombre de formes traversées par un tracé (`TraceCache.Cross`, `ShapesCrossed`) : le dénouage et le choix du
chemin comparent souvent les mêmes tracés (deux fois plus rapide sur les splines). Les ordres du dénouage sont des
tableaux d’indices, les permutations sont calculées une fois. Le résultat est identique (vérifié
sur 11 diagrammes, positions et tracés des deux optimiseurs) ; l’optimiseur physique est 3 à 4 fois plus rapide sur
les diagrammes de dépendances.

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
