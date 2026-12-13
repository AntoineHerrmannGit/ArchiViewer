# Géométrie et rendu

Cette page explique comment ArchiViewer calcule le dessin des formes et des liens, puis comment WPF l’affiche. Elle
suit l’ordre du calcul : les formes, le tracé d’un lien seul, puis l’**arrangement** de tous les liens ensemble.
Les mots en italique sont définis dans le [glossaire](glossaire.md).

## `ArchiViewer.Geometry` : la géométrie sans WPF

Toute la géométrie est calculée dans ce projet, avec ses propres primitives : `Point2D`, `Vector2D`, `Size2D`,
`Rect2D` (dossier `Primitives/`). Il ne dépend pas de WPF : on le teste avec xUnit, sans fenêtre.

| Dossier | Contenu |
|---|---|
| `Primitives/` | points, vecteurs, tailles, rectangles |
| `Shapes/` | contour des formes (`NodeGeometry`, catalogue `ShapeOutlines`, `NodeOutline`), tests géométriques (`Geometry2D`) ; `Shapes/Outlines/` : un contour par type de forme (`ShapeOutline`) |
| `Paths/` | figures (segments droits et Bézier), aplatissement en ligne brisée, calculs sur les lignes brisées |
| `Edges/` | tracé des liens : routeurs, découpe, assemblage, arrangement, mesure des défauts |

Trois composants utilisent ce projet :

| Composant | Ce qu’il en fait |
|---|---|
| l’éditeur | tracé affiché, déplacement des poignées |
| la vue | conversion en `System.Windows.Media.Geometry` par `WpfGeometry` |
| les moteurs de mise en page | mesure des croisements, des liens sous une forme et des liens trop près |

Le dessin et l’évaluation utilisent donc **exactement** le même tracé : ce que l’optimiseur compte est ce que
l’utilisateur voit.

## Formes

### Un contour par type de forme

Tout ce que la géométrie et le rendu savent d’un type de forme est rassemblé dans **une classe**, dérivée de
`ShapeOutline` (dossier `Shapes/Outlines/`). Le catalogue `ShapeOutlines.For(type)` donne le contour d’un type ;
c’est le seul endroit qui associe un `DiagramShapeKind` à sa géométrie.

| Classe | Types de forme | Dessin |
|---|---|---|
| `RoundedRectangleOutline` | rectangle, note | `Box`, coins de rayon 14 |
| `EllipseOutline` | ellipse | `Ellipse` |
| `DiamondOutline` | losange | `Path` : losange aux coins arrondis |
| `TextOutline` | texte | `Box` sans arrondi, sans trait visible |
| `IconOutline` | icône | `Box` (cadre pointillé de la sélection) |
| `TriangleOutline`, `HexagonOutline`, `OctagonOutline`, `ParallelogramOutline`, `CylinderOutline`, `DocumentOutline`, `CloudOutline` | triangle, hexagone, octogone, parallélogramme, cylindre, document, nuage | `Path`, tracé proportionnel (`ProportionalOutline`) |

**Contour proportionnel.** Les sept dernières formes dérivent de `ProportionalOutline` : la classe ne donne que
son tracé (`CreateRawFigure`, et pour le cylindre un trait intérieur, `CreateRawDetails`), dans un repère
quelconque. Le tracé est ramené au rectangle de la forme, qu’il touche sur ses quatre côtés, puis aplati en
polygone (12 points par courbe). Tout en découle : appartenance (pair-impair, plus l’écart de 3 px), entrée d’un
segment (coupé par les arêtes, milieu de chaque morceau testé : une droite qui passe par deux sommets est bien vue),
marge (forme agrandie autour de son centre jusqu’à ce que le bord le plus proche recule de la marge). Il n’y a pas de
sortie exacte d’une droite : la coupe des liens procède par dichotomie.

Un contour répond à cinq questions :

| Membre | Question | Utilisé par |
|---|---|---|
| `Drawing`, `CornerRadius`, `CreateFigure` | comment le dessiner ? | rendu WPF (`OutlineVisuals`) |
| `Contains` | ce point est-il dans le contour où s’arrêtent les liens ? | `NodeOutline.Contains` (coupe des liens) |
| `LineExit` | où cette droite sort-elle de ce contour (calcul exact, ou null) ? | `NodeOutline.LineExit` |
| `SegmentEntersUnit` | ce segment entre-t-il dans la forme pleine, ramenée au carré [-1, 1]² ? | `Geometry2D.SegmentEntersShape` (lien sous une forme) |
| `Growth`, `NearReach` | comment repousser le contour d’une marge ? | `Geometry2D.SegmentNearShape`, `LinkFaults` (lien trop près) |

### Le contour où s’arrêtent les liens

`NodeOutline` dit si un point est à l’intérieur du **contour où s’arrêtent les liens**, c’est-à-dire le contour réel
élargi d’un petit écart (`ArrowGap` = 3 px) pour que la pointe de flèche ne touche pas le trait. Il place la forme
(centre, demi-taille) puis interroge son contour :

| Forme | Contour des liens |
|---|---|
| rectangle, note | rectangle aux coins arrondis (rayon 14), comme le dessin |
| ellipse | ellipse |
| losange | losange arrondi (contour échantillonné près des sommets, test direct ailleurs) |
| texte | cadre du texte, plus une marge de 4 px (`TextMargin`) |
| icône | cadre du logo et du titre |

Pour une droite, `LineExit` calcule la sortie exactement (ellipse, cadres, arrondis), ce qui garde l’optimiseur
rapide. Un contour sans calcul exact rend null : la coupe du lien cherche alors la sortie par dichotomie avec
`Contains` (c’est le cas du losange).

### Ajouter un type de forme

1. ajouter une valeur à `DiagramShapeKind` (Domain). Les fichiers existants restent valides : les types sont
   enregistrés par leur nom ;
2. écrire son contour dans `Shapes/Outlines/`. Le plus simple : dériver de `ProportionalOutline` et donner le
   tracé (voir `HexagonOutline`, quelques lignes) ; le rendu WPF n’a alors rien à ajouter. Pour des calculs exacts
   ou des longueurs fixes en pixels, dériver de `ShapeOutline` ;
3. l’associer au type dans `ShapeOutlines.For` ;
4. compléter l’export et l’import DOT, le libellé du type (`Labels.Shapes`), et ajouter sa tuile à
   `BasicShapesLibrary` avec sa vignette (`ShapeIcons`) : un test vérifie qu’aucun type n’est oublié ;
5. tester la coupe des liens et les défauts (lien sous la forme, lien trop près).

## Le tracé d’un lien seul

### Les trois routeurs

Le tracé d’un lien dépend de son `Routing`. Chaque type de tracé est une stratégie `IEdgeRouter`, enregistrée dans
le catalogue `IEdgeRouterCatalog` :

| Routeur | Tracé automatique | Poignées |
|---|---|---|
| `StraightEdgeRouter` | segment droit entre les deux centres | — |
| `ManhattanEdgeRouter` | segments horizontaux et verticaux qui relient les centres des deux formes (voir ci-dessous) | une par segment visible ; elle le déplace perpendiculairement |
| `SplineEdgeRouter` | un point, au milieu des extrémités (courbe droite) ; la courbe passe par ses points (une Bézier pour un point, Catmull-Rom au-delà) | une par point |

**Tracé Manhattan par défaut.** Il relie les centres des deux formes et varie continûment avec leur position :

- s’il y a au moins 48 px d’espace en hauteur (deux sorties de 24 px), départ vertical à l’aplomb du centre de la
  source, piste horizontale au milieu de l’espace, arrivée verticale à l’aplomb du centre de la cible ;
- sinon, de même à l’horizontale ;
- un seul coin si les formes se chevauchent ;
- une piste de moins de 12 px rend le lien droit, à mi-chemin des deux centres (`ManhattanEdgeRouter.Legs`).

Une poignée de segment Manhattan relié à une forme reste en face d’elle, à 8 px de ses coins, attirée par le milieu
de son côté (sur lui, ou à 32 px au moins).

### Les étapes du calcul (`EdgeShapeBuilder.Build`)

Pour un lien, `EdgeShapeBuilder` enchaîne quatre étapes :

1. **Route** (`SingleTargetRoute`) : les points visés au départ et à l’arrivée, et les coins du tracé. Par défaut le
   lien vise le centre des formes, décalé par ses `EdgeEndOffsets` (voir l’arrangement plus bas).
2. **Segments** : le routeur transforme la route en figure (`PathFigure2D` : un point de départ et une liste de
   segments droits ou Bézier).
3. **Découpe** (`EdgeClipping.Clip`) : la figure, tracée d’un centre à l’autre, est coupée là où elle sort du contour
   de la source et là où elle entre dans celui de la cible.
4. **Assemblage** (`EdgeShapeAssembler`) : le résultat, l’`EdgeShape`, réunit la figure coupée, les pointes de
   flèche (`ArrowHead`), la position du libellé et les poignées d’édition (`EdgeEditHandle`).

Un lien relie toujours **une** source à **une** cible : l’`EdgeShape` contient une figure, une flèche de départ et
une flèche d’arrivée.

**Extrémités sur le contour réel.** Avec des points de passage, le départ et l’arrivée sont, à l’intérieur de la
forme, à l’aplomb du premier et du dernier point (`NodeGeometry.GetInnerAttachment`) : le dernier segment reste
perpendiculaire au côté. La découpe procède par dichotomie pour les courbes, et par De Casteljau pour garder des
segments de Bézier. Si les deux formes se chevauchent au point que les deux endroits de découpe s’inversent, le
tracé reste entier. Les flèches et le libellé se calculent sur le tracé coupé ; la poignée d’ajustement reste sur le
tracé complet.

### Points de passage

`DiagramEdge.Waypoints` contient 0 à 4 points, en coordonnées absolues.

- **Vide** : le tracé est automatique (`IEdgeRouter.GetWaypoints` le calcule).
- **Sinon** le routeur suit les points du lien : coins d’un tracé Manhattan, points d’une spline.
- Déplacer une poignée (`IEdgeRouter.DragEditHandle`) renvoie les points du tracé, **en même nombre** :
  l’utilisateur ne peut ni en ajouter ni en retirer.
- « Réinitialiser le tracé » les efface.

**Manhattan toujours orthogonal** (`ManhattanEdgeRouter.CreateRoute`). Le départ et l’arrivée rejoignent à angle
droit le premier et le dernier coin : à leur verticale si le coin est au-dessus ou en dessous de la forme, à leur
horizontale s’il est à côté. Des coins réglés qu’on ne peut plus rejoindre ainsi cèdent la place au tracé
automatique ; en dernier recours, un seul coin relie les centres. Une poignée ne déplace un segment que tant que les
coins restent hors des formes et que les segments reliés aux formes gardent 24 px au moins (la sortie droite) ;
au-delà, le segment s’arrête à cette limite. `ManhattanOrthogonalityTests` le vérifie sur plus d’un millier de
positions.

**Longueurs minimales à retenir** :

| Longueur | Valeur | Où |
|---|---|---|
| sortie droite d’une forme | 24 px (`ManhattanPaths.ExitLength`) | chemins choisis, poignées, pistes écartées et repoussées |
| segment du milieu | 12 px | en dessous, le lien devient droit |
| extrémité – contour | 3 px (`NodeOutline.ArrowGap`) | tous les liens |
| entre deux points d’attache d’un côté | 32 px | écartement, points d’attache fixés |
| écart entre deux pistes | 28 px | pistes séparées |

### Points d’attache fixés

`DiagramEdge.SourceAnchor` / `TargetAnchor` (`EdgeAnchorGeometry`, `AnchoredRoutes`).

- Un point d’attache est un **côté** et un **rang** : 0 au milieu, ± 1 tous les 32 px, à 16 px au moins des coins ;
  le rang est ramené sur le côté si la forme rétrécit.
- Sa position est là où l’aplomb du rang, parti de l’intérieur, franchit le contour réel (écart de 3 px compris).
- Un lien droit ou spline part exactement de ce point (pas de découpe).
- Un lien Manhattan vise l’aplomb du rang et sort par le côté du point. Sans coins réglés, son chemin est pris parmi
  ceux qui partent de ces côtés (le moins de coins, puis le plus court ; `ManhattanPathChoice` ne propose que
  ceux-là), et le segment relié au point n’a pas de poignée.
- Une extrémité fixée est **fixe** pour l’écartement : les autres s’en écartent de 32 px.
- À la souris (`DiagramViewModel.Connections`) : points proposés au survol en mode liaison, aimantés à 12 px ; lien
  créé par clics ou par glissement ; extrémités du lien sélectionné déplaçables (`DiagramEditor.SetEdgeEnd`, une
  entrée d’historique, cycle refusé).
- « Réinitialiser le tracé » et changer d’extrémité les effacent.
- Les optimiseurs (`ApplyLayout`, `LayoutResult.EdgeAnchors`) : le physique garde ceux qui ne nuisent pas
  (`AnchorPruning`), l’arbre les efface.

### Chemins des liens Manhattan

`ManhattanPaths` et `ManhattanPathChoice`, à la manière des flèches coudées d’Excalidraw. Un chemin est défini par
son côté de départ et son côté d’arrivée (`ManhattanPath`, 16 possibilités). Chaque chemin sort tout droit de sa
forme sur 24 px au moins, garde ses jambes à l’aplomb des points visés et ne repasse pas par les deux formes :

| Côtés | Chemin |
|---|---|
| opposés, qui se font face avec deux sorties de place | Z, piste au milieu de l’espace (I si elle ferait moins de 12 px) |
| opposés, sans assez d’espace | quatre coins, par le couloir le plus court (entre les formes ou autour) |
| perpendiculaires | L (un coin, à la croisée des aplombs) si le coin est au-delà des deux sorties, sinon trois coins |
| identiques | U, au-delà de la forme la plus avancée |

Le chemin d’un lien est choisi pendant l’arrangement (étape 4 ci-dessous). Il est porté par `EdgeEndOffsets.Path` :
il n’est pas enregistré dans le fichier, il est recalculé à chaque dessin.

## L’arrangement de tous les liens

Un lien ne peut pas être tracé seul : deux liens qui arrivent au même endroit d’une forme se superposeraient, deux
liens voisins peuvent se croiser « en X », deux pistes peuvent se confondre. `IEdgeShapeBuilder.Arrange` calcule donc
**tous les liens ensemble**. C’est ce qu’on appelle un *arrangement* ; il rend une `EdgeArrangement` (les formes de
tous les liens, plus une `EdgeLayoutMemory`).

### Vue d’ensemble

Chaque étape ne change que les `EdgeEndOffsets` d’un lien : décalage du point visé à la source et à la cible,
décalage de la piste, chemin choisi. Le tracé est ensuite recalculé avec ces décalages.

```text
EdgeEndSpreading.Arrange(liens)
 1. Écartement        EdgeEndSpreading       les extrémités trop proches sur une forme sont réparties (32 px)
 2. Dénouage          EdgeEndUntangling      deux liens d’un même côté qui se croisent échangent leurs places
 3. Pistes            ManhattanTrackSpreading  les pistes de Z qui se superposeraient sont séparées (28 px)
 4. Choix du chemin   ManhattanPathChoice    un lien Manhattan en faute essaie les 15 autres chemins
    └─ si un chemin a changé : refaire 1 à 3 avec les nouveaux chemins
 5. Fin               TraceCache.Complete    tracés retenus recalculés avec leurs poignées d’édition
```

Pendant un glissement, les étapes 2 et 4 sont sautées et l’ordre est figé (voir « Mémoire figée » plus bas).

L’éditeur (`DiagramEditor.GetEdgeShape`) calcule l’arrangement de tout le document et le garde tant qu’aucune
modification n’est en attente. Quand un lien change, il signale à la vue **tous** les liens : le dénouage d’une forme
dépend des liens qui croisent les siens. Pendant un glissement, l’ordre étant figé, il ne signale que les autres
liens des deux formes du lien. `IEdgeShapeBuilder.BuildAll` est un raccourci qui ne rend que les formes.

### Étape 1 : écartement, point attracteur

`EdgeEndSpreading`.

- Le centre visé (pour un lien Manhattan, le milieu du côté) **attire** les extrémités : une extrémité est
  exactement sur lui, ou à 32 px au moins de lui et des autres (`EdgeEndSpreading.Attraction`).
- Deux extrémités à moins de 32 px l’une de l’autre sur une même forme forment un *groupe d’extrémités*
  (`SpreadCluster`). Elles sont réparties perpendiculairement à leur direction d’arrivée, sur les places prises
  dans l’ordre 0, +32, −32, +64, −64…, tant qu’elles restent sur la forme (à 16 px de ses coins).
- Elles y sont rangées dans l’ordre de leur autre forme, pour ne pas se croiser ; le même sens est pris aux deux
  bouts, si bien que deux liens entre les mêmes formes restent parallèles.
- S’il n’y a pas assez de places (côté court), les dernières se confondent exactement sur la place la plus proche
  du point attracteur, plutôt que d’arriver presque au même endroit.
- Un lien Manhattan aux coins réglés ne bouge pas : ses extrémités sont fixes, et les autres liens du groupe prennent,
  dans le même ordre, les places à 32 px au moins d’elles. Comme la règle est la même avec ou sans extrémité fixe,
  quand on déplace une forme, les autres liens restent où ils étaient.
- Une jambe déplacée par sa poignée est attirée de même : le milieu du côté à moins de 16 px de lui, 32 px entre 16
  et 32.

### Étape 2 : dénouage

`EdgeEndUntangling`. L’ordre de l’autre forme ne suffit pas toujours : deux liens écartés sur un même côté peuvent se
croiser « en X » (une spline et un Manhattan entre deux formes, deux liens Manhattan qui arrivent sur une forme
depuis des hauteurs différentes).

- Pour chaque groupe d’extrémités, les mêmes places sont essayées dans un autre ordre : toutes les permutations
  jusqu’à 5 extrémités (119 ordres au plus), les échanges de voisines au-delà.
- Seuls les liens du groupe sont retracés. L’ordre est gardé s’il retire des croisements, comptés comme les
  optimiseurs (une fois par paire, hors des formes communes). À égalité, l’ordre ordinaire reste.
- Trois tours au plus : un échange peut en permettre un autre.
- Les extrémités fixes ne sont pas concernées.

**Comment c’est calculé vite.** Une extrémité ne dépend que de sa place, et les liens hors du groupe ne bougent pas.
Le nombre de croisements d’un ordre est donc une somme de deux sortes de termes, calculés une fois avant
d’essayer les ordres :

- pour chaque extrémité et chaque place : ses croisements avec les liens hors du groupe ;
- pour chaque paire d’extrémités à deux places : se croisent-elles ? (calculé à la demande, puis retenu).

Chaque ordre n’est alors plus qu’une somme, arrêtée dès qu’elle atteint le meilleur compte.

### Étape 3 : pistes séparées

`ManhattanTrackSpreading`. Des liens Manhattan en Z qui partagent une forme, dont les pistes sont dans le même sens,
à moins de 28 px l’une de l’autre et sur une partie commune, se superposeraient.

- Comme dans l’arbre de dépendances, chacun reçoit sa propre piste, à 28 px de ses voisines (moins si l’espace entre
  les formes est court, la piste restant à 24 px des formes).
- L’ordre est celui qui donne le moins de croisements dans le groupe (toutes les permutations jusqu’à 5 liens), puis
  le plus près du milieu.
- Une piste réglée est fixe : les autres prennent des places libres, deux de plus que nécessaire étant proposées pour
  qu’elles puissent la contourner plutôt que la croiser.
- Le décalage est `EdgeEndOffsets.Track`. Un lien qui commence ou cesse de partager une piste fait se décaler ses
  voisines d’un demi-écart.
- Seuls les Z ont une piste séparée.

### Étape 4 : choix du chemin Manhattan

`ManhattanPathChoice`. Le tracé par défaut reste la règle (départ vertical s’il y a 48 px de hauteur, sinon
horizontal). Mais un lien Manhattan automatique **en faute** essaie les 15 autres chemins :

- est en faute un lien qui passe sous une forme ou croise d’autres liens ;
- le meilleur chemin est gardé s’il réduit ses défauts (formes traversées, puis croisements) ; à défauts égaux, le
  moins de coins, puis le plus court ;
- un lien dont le premier ou le dernier coin est à moins de 24 px de sa forme (formes très proches) prend aussi le
  meilleur chemin qui respecte la sortie, s’il n’ajoute aucun défaut ;
- sinon, le tracé par défaut reste ;
- trois tours au plus ; si un chemin change, les étapes 1 à 3 sont refaites ;
- le choix tient compte de toutes les formes du diagramme (`IEdgeShapeBuilder.Arrange`, paramètre `obstacles`).

Le compte des défauts d’un essai s’arrête dès que l’essai ne peut plus battre le meilleur ni être gardé.

### Mesurer les défauts : `LinkFaults`

Les défauts d’un lien sont mesurés **partout de la même façon** par `LinkFaults` : au dessin (dénouage, choix du
chemin), dans l’arbre (`LayoutQuality`) et dans le moteur physique (`LayoutEvaluator`).

| Méthode | Question | Règle |
|---|---|---|
| `Cross` | deux lignes se croisent-elles ? | un croisement situé à moins de 8 px (`SharedEndTolerance`) d’une forme commune aux deux liens ne compte pas : deux liens qui partent de la même forme se touchent forcément |
| `FirstSegmentInside` | une ligne passe-t-elle sous une forme ? | le contour est réduit de 2 px (`ShapeInset`) : un lien qui frôle un bord ne compte pas |
| `FirstSegmentNear` | une ligne passe-t-elle trop près d’une forme ? | marge donnée par l’appelant (12 px pour l’optimiseur physique) |

Chaque test commence par comparer les rectangles englobants : deux lignes éloignées sont écartées sans calcul.

### Mémoire figée pendant un glissement

`EdgeLayoutMemory`. `IEdgeShapeBuilder.Arrange` rend, avec les formes, l’ordre des extrémités de chaque groupe et les
chemins choisis.

- Au début d’un déplacement de formes ou d’une poignée, l’éditeur les mémorise.
- Pendant le geste, un groupe dont les extrémités étaient toutes dans un même groupe garde cet ordre, et chaque lien
  son chemin, sans dénouage ni choix, donc sans saut (quitte à se croiser un instant).
- Un lien dont une forme bouge reçoit, comme avant, les coins de son chemin (un L garde son coin, qui suit la forme
  le long de sa piste).
- La mémoire est libérée au premier enregistrement (relâchement), et tous les liens sont redessinés.

### Déplacement des formes

`Editing/Routes/WaypointMove`. Au début du geste, les coins d’un lien Manhattan automatique sont figés
(`WaypointMove.Automatic`, identiques au tracé affiché, écart compris : rien ne saute au premier mouvement).

Quand **une seule** extrémité bouge :

- la piste (segment du milieu) reste en place ; elle n’est repoussée que si la forme vient à moins de 24 px d’elle,
  sans jamais traverser l’autre forme ;
- le coin voisin de la forme déplacée la suit le long de la piste : le lien vise toujours le même point d’elle ;
- un segment droit ou un Z (`MoveLegs`) : chaque jambe suit sa forme (celles d’un segment droit partent de lui, pour
  garder l’écart avec les autres liens) ; dès que la piste ferait moins de 12 px, le lien devient droit, à mi-chemin
  des deux jambes, puis redevient un Z quand elles s’écartent (les jambes se recalent alors de 6 px au plus) ;
- si le tracé n’est plus possible, le lien revient au tracé automatique (un changement de sens, quand les formes
  passent côte à côte, est le seul saut).

Quand les **deux** extrémités bougent, tout le tracé suit. En spline, un point suit en proportion de sa place le long
du lien. `ManhattanContinuityTests` fait glisser une forme par pas de 2 px et vérifie qu’aucune image ne saute.

### Coût d’un arrangement : `TraceCache`

Un arrangement essaie énormément de tracés : jusqu’à 119 ordres par groupe au dénouage, 15 chemins par lien en faute
au choix du chemin, et l’optimiseur physique demande des milliers d’arrangements. Pour un graphe de 12 formes et
33 liens, un arrangement construit environ 600 tracés et fait environ 18 000 tests de croisement.

Or, pendant un arrangement, **les formes ne bougent pas**. Le tracé d’un lien ne dépend que de ses
`EdgeEndOffsets`, qui ne prennent que quelques valeurs. `TraceCache` (un par arrangement, jeté à la fin) en profite :

| Ce qui est mémorisé | Clé | Pourquoi |
|---|---|---|
| le tracé (`CachedTrace` : forme, ligne brisée, rectangle englobant) | lien + décalages | le même tracé est demandé par plusieurs étapes et plusieurs tours |
| le croisement de deux tracés | paire de lignes, comparées par **identité** (`LinePairComparer`) | 40 à 64 % des tests portent sur une paire déjà comparée ; seulement au-delà de quatre paires de segments, car deux lignes droites se comparent plus vite qu’on ne retrouve le résultat |
| le nombre de formes traversées par un tracé | ligne | le choix du chemin le redemande à chaque tour |

D’autres économies complètent le cache :

- les tracés sont construits **sans poignées d’édition** (la moitié du coût d’un tracé Manhattan) ; seuls les
  tracés retenus sont reconstruits en entier à la fin (`Complete`) ;
- un lien (choix du chemin) ou un groupe (dénouage) déjà essayé depuis le dernier changement n’est pas réessayé : il
  prendrait la même décision ;
- les permutations du dénouage sont calculées une fois pour toutes (tableaux d’indices).

Ces économies ne changent **aucun** résultat : la même question reçoit la même réponse, plus vite. Cela a été
vérifié sur 11 diagrammes (positions et tracés des deux optimiseurs, octet par octet).

**Comparer par identité est sûr** parce qu’une ligne brisée n’est jamais modifiée après sa création : une étape qui
change un tracé en crée un nouveau.

### Tracé de recherche

`SearchShapes`, `SearchEdgeShapeBuilder`. L’optimiseur physique cherche d’abord avec l’ancien calcul (extrémités sur
le rectangle englobant, `BoundingBoxAttachment`, sans découpe ni écartement), plus proche de la droite entre les
centres sur laquelle raisonnent ses heuristiques, puis affine avec le tracé dessiné (voir
[Moteur physique](mise-en-page-physique.md#tracé-de-recherche-puis-affinage-au-tracé-dessiné)).

## Libellés

L’apparence du libellé (police 11, marges 4 × 2, largeur maximale 220) est définie une seule fois, dans
`EdgeLabelStyle` ; `EdgeElement` l’affiche avec ces valeurs. `IEdgeLabelMeasurer` donne la taille de son cadre :
une estimation par défaut (`EstimatedEdgeLabelMeasurer`), remplacée dans l’application par une mesure WPF exacte
(`WpfEdgeLabelMeasurer`). L’optimiseur s’en sert pour qu’aucun libellé ne recouvre une forme.

`BezierMath` et `PolylineMath` calculent les points, les longueurs, les tangentes, le point le plus proche et
l’échantillonnage. `PathFlattening` transforme une figure en ligne brisée (12 points par courbe) ; c’est sur cette
ligne que se font tous les tests de croisement.

## Ajouter un tracé de lien

1. ajouter une valeur à `EdgeRouting` (Domain) ;
2. implémenter `IEdgeRouter` dans `Geometry/Edges` ;
3. l’enregistrer dans `AddArchiViewerGeometry()` (`TryAddEnumerable`) ;
4. accepter la nouvelle valeur dans le validateur, qui vérifie `Enum.IsDefined` ;
5. réécrire le diagramme de démonstration si le format change (voir [Fichiers](fichiers-parametres.md)).

## Rendu WPF (`UI.Controls`, `UI.Views`)

- **`DiagramSurface`** (UserControl) contient :
  - un `ScrollViewer`, qui gère le zoom, le défilement et le recentrage ;
  - un `ItemsControl` lié à `DiagramViewModel.Items`, dont le panneau est un `Canvas`.

  Son code-behind est découpé par thème : `.Mouse` (souris), `.Panning` (déplacement de la vue), `.Scrolling`
  (zoom et défilement), `.Export` (rendu pour l’export PNG), `.DragDrop` (dépôt d’un modèle de bibliothèque).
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
- **`OutlineVisuals`** : crée le fond, le trait et le découpage d’image d’une forme à partir de son contour
  (`ShapeOutline.Drawing`) ; `NodeElement` n’a aucun cas particulier par type de forme pour le dessin.

## Export PNG

`PngDiagramExporter` (dans App) :

1. retrouve la `DiagramSurface` du document à exporter (`DiagramSurface.FindFor`) ;
2. rend **tout** le diagramme, y compris hors écran (`DiagramSurface.RenderForExport()`) ;
3. écrit le fichier par `IFileStorage`, donc de façon atomique.

Les exports JSON, DOT, GraphML et CSV ne dépendent pas de WPF : ils vivent dans Persistence.
