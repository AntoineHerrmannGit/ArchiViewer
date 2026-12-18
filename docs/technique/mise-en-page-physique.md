# Moteur de mise en page physique (« Optimiser le diagramme »)

Projet : `src/Core/ArchiViewer.Layout.Physics`. Point d’entrée : `PhysicsLayoutEngine`, implémentation de
`ILayoutEngine`. Son identifiant est `physique` et son nom affiché « Disposition physique ».

## Le besoin

| # | Règle | Traitement |
|---|---|---|
| 0 | Aucun lien ne court sur un autre (liens superposés) | **impérative** : priorité 0, la plus forte (choix de l’utilisateur) |
| 1 | Pas de chevauchement de formes | **impérative** : priorité 1 |
| 2 | Aucun lien ne recouvre une forme ni ne passe dessous | **impérative** : priorité 2 |
| 3 | Les membres d’un groupe restent proches **et** les groupes sont distinguables (distance moyenne intra-groupe < distance aux autres formes) | coût pondéré |
| 4 | Nombre de croisements de liens minimal | coût pondéré, fortement pondéré |
| 5 | Positions proches des positions de départ | coût pondéré, faible |
| — | Un texte relié à une forme lui reste attaché exactement ; un texte isolé est libre | contrainte du modèle |

La règle 5 n’est pas une fin en soi. Elle sert à **ne pas détruire l’organisation conceptuelle** imaginée par
l’utilisateur et à éviter les dispositions « carrées » ou uniformes. Une disposition mieux regroupée (règles 3 et 4)
peut donc l’emporter sur la proximité.

## Pourquoi un modèle physique plutôt qu’une grille

Une recherche sur grille produit des diagrammes alignés et uniformes : toutes les formes finissent sur les nœuds de
la grille, et l’intention de l’auteur disparaît. Ici, les formes sont des **corps dans un plan continu**, comme les
molécules d’un gaz :

- elles peuvent aller dans n’importe quelle direction ;
- elles peuvent passer en coordonnées négatives pendant le calcul ; tout le diagramme est décalé d’un bloc à la fin ;
- elles s’arrangent sous l’effet de forces locales.

Le résultat garde la « forme » du diagramme d’origine.

## Vue d’ensemble

Le moteur alterne deux familles de mécanismes :

- une **simulation de forces** (des ressorts et des répulsions) qui laisse les formes trouver un équilibre ;
- des **recherches discrètes** qui essaient des mouvements francs (déplacer, échanger, retourner un groupe) que les
  forces seules ne trouveraient jamais, et ne gardent que ceux qui améliorent la note.

`Compute` est découpé en étapes nommées, une méthode chacune :

```
Compute(document)
 ├─ LayoutModel.Build            corps, satellites (textes collés), groupes, familles (matrice d’adjacence)
 ├─ LayoutBaseline.Measure       note, liens trop près, croisements visibles de départ (tracé dessiné)
 ├─ SearchStarts : Parallel.For sur 7 « départs », tracé de recherche ── pour chacun, GlobalStarts.Apply puis
 │     StartSearch.Run :
 │     répéter au plus Rounds fois :          (les essais des étapes 4 à 6 et du recuit sont
 │                                             évalués en parallèle : TrialWorkers)
 │        1. ForceSimulation.Run       relaxation, température décroissante
 │        2. OverlapRemover.Apply      supprime les chevauchements restants
 │        3. ObstacleSearch.Run        pousse les formes traversées par un lien
 │        4. RelocationSearch.Run      essaie les formes en faute loin de leur place
 │        5. BlockMoveSearch.Run       retourne, tourne ou échange des groupes et des familles
 │        6. CrossingSwapSearch.Run    échange des formes pour défaire des croisements
 │        garder le meilleur état ; arrêter si un tour n’apporte rien
 │     AnnealingSearch.Run             recuit depuis le meilleur état, puis étapes 3 à 6 s’il trouve mieux
 ├─ choisir le meilleur départ (à égalité : le premier → déterministe)
 ├─ Refine : Parallel.For sur 4 départs locaux repris depuis lui, tracé dessiné ── StartSearch.Run
 ├─ garder le meilleur parmi la disposition trouvée et les 4 affinages, notés avec le tracé dessiné
 ├─ AnchorPruning      points d’attache fixés gardés s’ils ne nuisent pas
 ├─ IsWorthApplying ?  sinon : dégagement seul de la disposition de départ (résultat vide s’il n’apporte rien)
 └─ Clear              ClearanceSearch, LinkPullSearch (nouvelle disposition seulement), puis
                       LayoutModel.ToPositions (décalage d’ensemble si coordonnée < 0) et bilan
```

### Lire le code dans l’ordre

| Étape | Fichier | À lire pour comprendre |
|---|---|---|
| point d’entrée | `PhysicsLayoutEngine.cs` | `Compute` et ses étapes `SearchStarts`, `Refine`, `Clear` |
| modèle | `Model/LayoutModel.cs` | corps, satellites, instantanés, `Clone` |
| un départ | `Search/StartSearch.cs` | les tours, l’ordre des recherches, le recuit |
| un essai | `Search/Trial.cs`, `Search/TrialWorker.cs` | stabiliser puis noter ; un espace d’essai par fil |
| la note | `Evaluation/LayoutEvaluator.cs`, `Evaluation/LayoutScore.cs` | ce qui est compté et dans quel ordre |
| départ et bilan | `Evaluation/LayoutBaseline.cs` | note, liens trop près et croisements visibles avant optimisation |
| les forces | `Simulation/ForceSimulation.cs` | une itération : forces, puis déplacement borné |

## Le modèle (`Model/LayoutModel.cs`)

Chaque forme est un **corps** rectangulaire repéré par son **centre**. Les forces sont ainsi symétriques, et échanger
deux formes de tailles différentes revient à échanger leurs centres.

- **Satellite** : une forme Texte reliée à au moins une forme non texte. Elle devient le satellite de la plus proche
  de ces formes (écart bord à bord au départ ; à égalité, la première dans l’ordre du document), appelée sa
  **porteuse** :
  - elle garde **exactement** son décalage par rapport à sa porteuse ;
  - elle peut la chevaucher (un titre posé sur une forme) ;
  - les forces qu’elle subit sont transmises à sa porteuse.

  Une porteuse n’est jamais un texte : il n’existe pas de chaîne de satellites.
- **Note** : traitée comme un rectangle (corps ordinaire, jamais satellite).
- **Texte libre** : un texte sans lien. Il se comporte comme un rectangle, mais son ressort d’ancrage est réduit
  (`FreeTextAnchorFactor`) : il est « très libre ».
- **Groupes** : l’indice de groupe de chaque corps est tiré de `GroupId`.
- **Familles** : l’indice de famille vient de la matrice d’adjacence (voir plus bas).
- **Ancrage** : le point vers lequel tire le ressort d’ancrage. C’est d’abord la position initiale. Un échange
  accepté échange aussi les ancrages, sinon le ressort annulerait l’échange.
- **Instantanés** : `Snapshot()` et `Restore()` copient toutes les positions et les ancrages. Ils servent à tester
  un mouvement puis à revenir exactement en arrière, ou à transmettre une disposition d’un fil à un autre.
- **Copie** : `Clone()` donne un modèle indépendant pour un autre fil (positions et formes placées copiées ; liens,
  groupes et satellites partagés en lecture, car ils ne changent pas pendant la recherche).
- **Positions finales** : `ToPositions()` rend le coin supérieur gauche de chaque forme, avec un décalage d’ensemble
  si une coordonnée est négative.

## Les forces (`Simulation/ForceSimulation.cs`)

À chaque itération, on calcule la force totale sur chaque corps. Chaque corps se déplace ensuite dans la direction
de cette force, d’une distance plafonnée par la **température** T. Celle-ci décroît linéairement :

- en début de relaxation, le « gaz » est chaud et les formes traversent le plan ;
- à la fin, elles se figent dans un équilibre.

Les forces ci-dessous sont exprimées en fonction de l’**écart** `gap` entre les rectangles, c’est-à-dire la
distance bord à bord, négative s’ils se chevauchent. Une force positive éloigne les deux corps.

| Force | Formule | Rôle |
|---|---|---|
| **Contact** (cœur de Van der Waals) | `ContactStiffness · (Margin − gap)` si `gap < Margin` | forte répulsion à courte distance ; c’est l’équilibre recherché par l’utilisateur |
| **Lien** (ressort) | `LinkStiffness · (LinkRestLength − gap)` | attire deux formes reliées trop éloignées, repousse deux formes trop proches |
| **Répulsion faible** (formes non reliées) | `RepulsionStrength · (1 − gap / RepulsionRange)` si `gap < RepulsionRange` | répartit l’espace sans action à distance illimitée : le diagramme n’« explose » pas |
| **Séparation des groupes** | `GroupSeparationStiffness · (GroupSeparation − gap)` entre groupes différents | garde les groupes distincts |
| **Cohésion des groupes** | `GroupStiffness ·` (centre du groupe − position) | le groupe est une molécule souple, pas un bloc rigide |
| **Cohésion des familles** | `BlockStiffness ·` excès au-delà du rayon naturel `LinkRestLength · √n` | rapproche les formes très reliées sans tasser une famille déjà compacte |
| **Ancrage** | `AnchorStiffness ·` (ancre − position) | garde la disposition proche de l’intention de départ |
| **Dégagement des liens** | `EdgeClearanceStiffness ·` (marge − distance au segment), selon la normale | écarte une forme d’un lien qui ne la concerne pas ; les extrémités du lien reçoivent la réaction opposée |
| **Dégagement des libellés** | `EdgeClearanceStiffness ·` (marge / 2 − écart au cadre du libellé), depuis le centre du libellé | écarte une forme du libellé d’un lien ; les extrémités du lien (qui emportent le libellé) reçoivent la réaction. Si la forme est une extrémité, la réaction va à l’autre : le lien s’allonge |

Le dégagement utilise le **vrai tracé** des liens (droit, spline ou Manhattan), recalculé toutes les
`RouteRefreshInterval` itérations : entre deux calculs, les formes ne bougent que de quelques pixels.

Deux corps qui se déplacent ensemble (un satellite et sa porteuse) n’exercent aucune force l’un sur l’autre.

Lorsque deux centres coïncident, une direction fixe, déduite des indices, les sépare. Les forces n’utilisent **aucun
hasard** ; seul le recuit tire des mouvements, avec une suite pseudo-aléatoire à graine fixe (voir plus bas).

## La matrice d’adjacence (`Clustering/AdjacencyOrdering.cs`)

L’idée vient de l’utilisateur : « diagonaliser par blocs » la matrice d’adjacence **uniquement par échanges de
lignes et de colonnes**. Réordonner les formes revient à appliquer la même permutation aux lignes et aux colonnes.
Une bonne permutation rassemble les 1 près de la diagonale, et des blocs carrés apparaissent : ce sont les familles.

1. **Ordre initial** (Cuthill–McKee). Pour chaque composante connexe, on part d’une forme de degré minimal, puis on
   ajoute ses voisins par degré croissant, en largeur d’abord. C’est une simple permutation.
2. **Raffinement par échanges.** On échange deux positions de l’ordre tant que cela diminue la somme
   Σ |rang(u) − rang(v)| sur les liens, c’est-à-dire la largeur de bande. Seuls des additions et des échanges sont
   utilisés, sans multiplication ni division sur la matrice. Le raffinement s’arrête après au plus 20 passes.
3. **Découpage en blocs.** On parcourt l’ordre en comptant les liens qui franchissent chaque coupure :
   - on coupe toujours quand ce nombre vaut 0 ;
   - on coupe aussi quand il vaut 1, si chaque côté compte au moins 3 formes.

   Une forme seule n’appartient à aucune famille (indice −1).

Les familles servent à deux choses :

- une **force** : une attraction faible vers le centre de la famille, au-delà de son rayon naturel ;
- un **coût** : l’étalement de la famille, `BlockSpreadWeight`.

Elles orientent la disposition vers des grappes lisibles sans jamais l’imposer.

## Évaluation (`Evaluation/LayoutEvaluator.cs`)

Chaque disposition candidate reçoit une note `LayoutScore` **exacte** :

- **Tracé** : les liens sont tracés par `IEdgeShapeBuilder`, exactement comme à l’écran (`BuildRoutes` rend les
  tracés et les cadres des libellés en une fois, `LinkRoutes` ; les mesures qui suivent peuvent les réutiliser). Leurs réglages manuels sont
  effacés, comme ils le seront après l’optimisation. Chaque Bézier est échantillonnée en 12 points.
- **Comparaison lexicographique**, dans cet ordre :
  1. `Overlaps`, le nombre de chevauchements :
     - paires de formes qui se chevauchent (satellite et porteuse exceptés) ;
     - paires (libellé de lien, forme) à moins de `LabelClearance` (4 px), extrémités du lien comprises : un
       libellé ne doit ni recouvrir une forme ni être recouvert par elle. Seul un lien entre une forme et un texte
       collé à elle est ignoré, puisqu’ils se déplacent ensemble ;
  2. `EdgesThroughShapes`, le nombre de paires (lien, forme) où le lien entre dans une forme qui ne le concerne pas :
     - le test se fait sur la **vraie** forme (ellipse, losange ou rectangle) ;
     - le contour est réduit de 2 px, pour qu’un lien qui frôle un bord ne compte pas ;
  3. `Weighted`, le coût pondéré, qui fait la somme de :
     - `CrossingWeight ×` croisements, comptés une fois par paire de liens ; un croisement situé dans une forme
       commune aux deux liens est ignoré (règles communes à tout le code : `LinkFaults`, voir
       [Géométrie](geometrie-rendu.md#mesurer-les-défauts--linkfaults)) ;
     - `SpacingWeight ×` manque d’espacement sous la marge ;
     - `GroupWeight ×` max(0, distance moyenne intra-groupe − distance moyenne à la forme étrangère la plus proche) ;
     - `GroupIntrusionWeight ×` nombre de formes étrangères dans le rectangle englobant d’un groupe ;
     - `BlockSpreadWeight ×` étalement des familles au-delà de leur rayon naturel ;
     - `DisplacementWeight ×` déplacement depuis le départ, **translation d’ensemble retirée** : faire glisser tout
       le diagramme ne coûte rien.

## Recherches discrètes (`Search/`)

Les forces seules restent prises dans des minima locaux : deux liens croisés ne se décroisent pas en tirant
dessus. Des recherches s’en chargent. Elles suivent toutes le même schéma, appelé un *essai* :

1. partir d’une disposition (un instantané) ;
2. appliquer un mouvement ;
3. laisser évoluer un peu (`Trial.Settle` : quelques itérations de forces, puis suppression des chevauchements) ;
4. noter la disposition obtenue ;
5. la garder si elle est meilleure, sinon revenir exactement à la disposition de départ.

Un déplacement emporte toujours l’ancrage de la forme (`LayoutModel.MoveBody`), sinon le ressort d’ancrage le
défairait. Les essais des relocalisations, des blocs, des échanges et du recuit sont évalués en parallèle, sans
changer le résultat (voir [Essais en parallèle](#essais-en-parallèle)).

- **`CrossingSwapSearch`** : pour chaque paire de liens a–b et c–d qui se croisent, on essaie d’échanger une
  extrémité de l’un avec une extrémité de l’autre (a↔c, a↔d, b↔c, b↔d).
  - On échange les centres **et** les ancrages ; un satellite part avec sa porteuse.
  - Le système évolue ensuite pendant `SwapRelaxationIterations` itérations, car les formes n’ont pas la même
    taille. Puis les chevauchements sont supprimés.
  - L’essai est gardé seulement si la note s’améliore.
  - Le nombre d’essais est plafonné par `MaximumSwapEvaluations`.
- **`ObstacleSearch`** : pour chaque lien qui passe encore sous une forme, on pousse la forme hors du segment en
  cause, perpendiculairement à lui, juste assez pour laisser la marge. Le calcul de cette poussée (normale au
  segment, distance signée, demi-largeur de la forme dans cette direction) est commun avec le dégagement final :
  `SegmentSide`. On essaie d’abord le côté où elle se trouve
  déjà, puis l’autre. Le nombre d’essais est plafonné par `MaximumObstacleEvaluations`.
- **`OverlapRemover`** : il sépare les paires encore trop proches selon l’axe qui demande le moins de déplacement,
  en 200 passes au plus. Il garantit en pratique la règle 1.

### Libellés des liens

Le cadre d’un libellé est centré sur le point que calcule `IEdgeShapeBuilder` (comme à l’écran, décalages de
l’utilisateur compris). Sa taille vient de `IEdgeLabelMeasurer` (Geometry), avec l’apparence commune de
`EdgeLabelStyle` (police 11, marges 4 × 2, largeur maximale 220 avant retour à la ligne) :

- **`EstimatedEdgeLabelMeasurer`**, enregistré par défaut et utilisé par les tests : estimation prudente
  (largeur moyenne par caractère, retour à la ligne mot par mot) ;
- **`WpfEdgeLabelMeasurer`** (application) : mesure exacte avec la police du diagramme. Il utilise
  `FormattedText`, utilisable hors du fil de l’interface, et un cache partagé, car l’optimiseur l’appelle depuis
  plusieurs fils. L’écart avec le `TextBlock` affiché est inférieur à 1 px (arrondi vers le haut).

`LayoutModel.Build` mesure chaque libellé une fois (`LayoutLink.LabelSize`) ; `LayoutEvaluator.BuildRoutes` rend les
tracés et les cadres des libellés (`LinkRoutes`).

`OverlapRemover`, avec les tracés, dégage ensuite les libellés : une forme étrangère au lien sort du libellé par
le plus court chemin ; si c’est une extrémité, les deux extrémités s’écartent selon l’axe du lien, ce qui éloigne
le libellé. On pousse 1 px au-delà de l’écart demandé (sinon l’arrondi laisse le libellé « trop près »). Formes et
libellés alternent, 8 fois au plus : dans une zone encombrée, une forme sortie d’un libellé peut heurter une autre
forme qui la renvoie ; la note écarte alors cette disposition.

### Longs déplacements

Les recherches ci-dessus ne font que des pas courts : une meilleure disposition qui demande de faire traverser le
diagramme à une forme, ou de retourner tout un groupe, restait hors d’atteinte. Quatre mécanismes s’en chargent.
Sur des cas construits, chacun résout seul au moins un cas où les autres échouent (`LongMoveTests`).

- **Relocalisations (`RelocationSearch`)** : les formes « en faute » (`Trial.Penalties` : croisements et liens
  sous une forme qui les concernent) sont essayées, de la plus pénalisée à la moins pénalisée :
  - au point d’équilibre de leurs voisins et aux huit places autour de chaque voisin, à une longueur de lien
    (`RelocationCandidates`). Une **estimation rapide**, avec des liens droits de centre à centre, classe ces
    places, et seules les `RelocationCandidates` (4) meilleures sont jugées avec le vrai tracé ;
  - à la place des deux formes les plus proches du point d’équilibre des voisins (échange à longue distance).

  Le meilleur essai est gardé s’il améliore la note. Budget : `MaximumRelocationEvaluations`.
- **Blocs (`BlockMoveSearch`)** : un groupe ou une famille de la matrice qui contient une forme en faute est
  retourné (horizontalement, verticalement), tourné (¼, ½, ¾ de tour) autour de son centre, ou échangé avec un
  autre bloc, d’un seul coup. Pièce par pièce, ces mouvements passeraient par des chevauchements. Les satellites
  gardent leur décalage. Budget : `MaximumBlockEvaluations`.
- **Recuit simulé (`AnnealingSearch`)** : depuis la meilleure disposition d’un départ, s’il reste des fautes ou
  des croisements, `AnnealingSteps` mouvements tirés au hasard (relocalisation, échange de deux formes, bloc),
  de préférence sur les formes en faute. Un mouvement qui dégrade la note de Δ est accepté avec la probabilité
  e<sup>−Δ/T</sup> ; T baisse géométriquement de `AnnealingStartTemperature` à `AnnealingEndTemperature`. Cela
  permet de franchir une étape moins bonne vers une meilleure disposition.
  - Le recuit a besoin d’une seule valeur : chaque faute prioritaire y coûte `AnnealingFaultCost`. La meilleure
    disposition rencontrée est, elle, choisie avec la note lexicographique habituelle.
  - Le hasard vient de `DeterministicRandom` (SplitMix64), à graine fixe (`AnnealingSeed`, différente pour chaque
    départ) : le calcul reste reproductible, indépendamment de l’implémentation de `System.Random`.
  - Si le recuit trouve mieux, les recherches locales affinent son résultat.
- **Départs globaux (`Starts/GlobalStarts.cs`)** : voir la section suivante.

## Plusieurs départs

Le système de forces est **chaotique** : un réglage légèrement différent mène à un autre équilibre, parfois bien
meilleur, parfois pire. Sur le diagramme de démonstration, un seul départ donnait selon les réglages entre 2 et 9
croisements.

`StartPlans` lance donc sept départs déterministes **en parallèle** (`Parallel.For`) :

| Départ | Disposition initiale | Réglages |
|---|---|---|
| 1 | celle de l’utilisateur | les réglages de base |
| 2 | celle de l’utilisateur | liens et marges plus longs (×1,25 et ×1,2), ce qui laisse plus de place pour démêler |
| 3 | celle de l’utilisateur | liens et marges encore plus longs (×1,5 et ×1,4) |
| 4 | celle de l’utilisateur | sans les familles de la matrice |
| 5 | par couches, de haut en bas | les réglages de base |
| 6 | par couches, de gauche à droite | les réglages de base |
| 7 | grille en serpentin, dans l’ordre de la matrice | les réglages de base |

Les départs 5 à 7 (`UseGlobalStarts`) sont calculés à partir des seuls liens :

- **Par couches** (à la Sugiyama) : les cycles sont rompus par un parcours en profondeur ; chaque forme va dans
  la couche qui suit la plus éloignée de ses sources ; dans une couche, les formes sont d’abord rangées comme chez
  l’utilisateur, puis par barycentre de leurs voisins des couches adjacentes (8 passes).
- **Grille par familles** : grille presque carrée parcourue en serpentin, dans l’ordre de la matrice d’adjacence ;
  deux formes consécutives, souvent reliées, restent voisines.
- Seules les formes reliées sont replacées ; les formes isolées (souvent des annotations) restent où elles sont.
  La nouvelle disposition est centrée sur l’ancienne et les ancrages suivent.
- L’éloignement (`DisplacementWeight`) reste mesuré depuis la disposition de l’utilisateur : un départ global
  ne l’emporte que s’il apporte nettement plus, par exemple plusieurs croisements en moins.

Tous les départs sont notés avec les **réglages de base**, et on garde le meilleur. À égalité, c’est le premier :
le résultat ne dépend donc pas de l’ordre d’exécution des fils.

## Essais en parallèle

`Search/TrialWorkers.cs`, `Search/TrialWorker.cs`.

**L’idée.** Le résultat d’un essai ne dépend que de la disposition de départ et du mouvement. Deux essais partis de
la même disposition peuvent donc être évalués en même temps, sur deux fils, pourvu que chacun ait **son propre
espace de travail**. Un `TrialWorker` est cet espace : une copie du modèle (`LayoutModel.Clone`), sa simulation et
son évaluateur. `TrialWorkers` en garde autant qu’il faut et leur distribue les essais par lots de
`TrialWorkers.BatchSize` (6).

**Pourquoi le résultat ne change pas.** Les résultats d’un lot sont relus **dans l’ordre** des essais, comme si on
les avait évalués l’un après l’autre. Un essai évalué « pour rien » (parce qu’un essai précédent du lot a été gardé)
est simplement oublié. Chaque recherche applique cette règle à sa façon :

| Recherche | Ce qui est évalué ensemble | Ce qui est gardé |
|---|---|---|
| relocalisations | tous les essais d’une forme, et ceux des formes suivantes tant que le lot n’est pas plein (une forme qui échoue ne change rien) | la première forme qui améliore prend le meilleur de ses essais |
| échanges, blocs | les essais suivants, dans l’ordre | le premier qui améliore (`FirstBetter`) ; les suivants sont oubliés |
| recuit | les pas suivants, préparés comme s’ils devaient tous être refusés | le premier pas accepté ; le générateur revient à l’état qui suivait ce pas |

Le cas du recuit demande une explication. Tant que les pas sont refusés, la disposition et les pénalités ne changent
pas, et le pas suivant ne dépend que des tirages au hasard. On peut donc préparer plusieurs pas d’avance. Au
premier pas accepté, la suite du lot est oubliée et `DeterministicRandom.State` est remis à l’état qui suivait ce pas :
les tirages suivants sont exactement ceux d’une exécution pas à pas.

**Tracés frais.** La simulation recalcule le vrai tracé des liens toutes les `RouteRefreshInterval` itérations et
garde l’ancien entre deux. Chaque stabilisation commence par `ForgetRoutes()`, pour qu’un essai ne dépende jamais
des tracés d’une autre disposition, quel que soit le fil qui l’évalue.

**Ramasse-miettes serveur.** Les fils d’essai allouent beaucoup (tracés). Avec le ramasse-miettes « poste de
travail », chaque collecte arrêtait tous les fils : le calcul était deux fois plus lent. L’application active donc
le ramasse-miettes serveur (`ServerGarbageCollection` dans `ArchiViewer.App.csproj`) ; il coûte environ 20 Mo au
repos. Pour mesurer des durées dans les tests, définir `DOTNET_gcServer=1`.

**À retenir pour modifier une recherche.** Un mouvement s’écrit comme une fonction `Action<LayoutModel>` qui
s’applique au modèle **qu’on lui donne** (celui du fil d’essai), jamais au modèle de la recherche. Les informations
dont il a besoin (forme, place, partenaire) sont calculées avant, sur la disposition de départ.

## Tracé de recherche, puis affinage au tracé dessiné

Les heuristiques raisonnent sur la **droite entre les centres** : ressorts des liens, estimation des relocalisations
(`RelocationCandidates`), tests de croisement de cette estimation. Le tracé dessiné (extrémités sur le contour réel,
liens écartés, voir `geometrie-rendu.md`) s’en éloigne, surtout en Manhattan : un tracé qui part du centre forme des
Z plus larges. Mesure sur 24 variantes de la démo, écart moyen d’un lien Manhattan à cette droite : 143 px avec le
tracé dessiné, 88 px avec l’ancien calcul. Rechercher directement avec le tracé dessiné donnait 34 croisements en
tout, contre 10 avec l’ancien calcul.

Le moteur procède donc en deux temps :

1. **Recherche** avec le tracé de recherche (`IEdgeShapeBuilder.SearchShapes`, `SearchEdgeShapeBuilder`) : l’ancien
   calcul, extrémités sur le rectangle englobant, sans découpe ni écartement. C’est là que se trouve la bonne
   disposition.
2. **Affinage** avec le tracé dessiné (`RefinementPlans`) : les quatre réglages des départs locaux, repris depuis la
   disposition trouvée, avec leurs propres graines de recuit. Le résultat est jugé sur ce que l’utilisateur verra.
   Sans affinage, le tracé dessiné laisse des liens sous une forme ; avec un seul départ d’affinage, 14 croisements
   sur les 24 variantes ; avec deux, 7 ; avec quatre, **6**.

Le bilan affiché et la décision d’appliquer utilisent le tracé dessiné.

Le tracé dessiné comprend le **dénouage** des extrémités (`EdgeEndUntangling`, voir `geometrie-rendu.md`) : deux liens
qui se croisent « en X » près d’une forme commune échangent leurs places sur elle. L’affinage et le bilan en profitent
sans autre changement du moteur ; la recherche, sur le tracé de recherche, ne l’utilise pas. Mesure sur les 24
variantes de la démo (2026-12-12) : **12 → 9** croisements en tout, pour un calcul environ 25 % plus long (253 s au
lieu d’environ 200 s pour les 24 variantes).

Le tracé dessiné comprend aussi le **choix du chemin** des liens Manhattan (`ManhattanPathChoice`) : un lien qui croise
ou passe sous une forme prend un autre chemin (L, U, détour). Mesure sur les mêmes 24 variantes (2026-12-12) :
**9 → 0** croisement, aucun lien sous une forme, en 189 s (les dispositions sans défaut s’atteignent plus vite).

## Dégagement final : liens trop près d’une forme

Un lien peut longer le contour d’une forme qui n’est pas l’une de ses extrémités sans entrer dedans : il ne compte pas
comme un lien sous une forme (forme réduite de 2 px), mais le diagramme devient ambigu. Exemple réel sur l’analyse
d’ArchiViewer : le lien `Geometry → Domain` passait à 0,2 px du bas de `Layout`.

- **Mesure** : `LayoutEvaluator.FindEdgesNearShapes`, paires (lien, forme) à moins de
  `PhysicsLayoutOptions.EdgeShapeClearance` (**12 px**) du contour, liens sous une forme exclus.
  `Geometry2D.SegmentNearShape` agrandit la forme de la marge (coins vifs : un peu plus que la marge près d’un coin,
  jamais moins).
- **Priorité** (choix de l’utilisateur, 2026-12-12) : **après les croisements**. La marge n’entre pas dans la note de
  la recherche ; une dernière passe (`Search/ClearanceSearch`, poussée calculée par `SegmentSide`) écarte la forme du segment (juste assez, puis une
  demi-marge de plus ; ou d’après tous les liens qui la frôlent), ou déplace les extrémités du lien dans l’autre sens.
  Un mouvement n’est gardé que s’il réduit le nombre de liens trop près sans ajouter de chevauchement, de lien sous une
  forme ni de **croisement visible**. Budget : `MaximumClearanceEvaluations` (80). La passe s’applique aussi quand
  aucune meilleure disposition n’est trouvée : le diagramme de départ est alors seulement dégagé.
- **Croisements visibles** (`LayoutEvaluator.CountVisibleCrossings`) : chaque lien est prolongé jusqu’au contour de
  ses formes. Un lien s’arrête à 3 px du contour (`NodeOutline.ArrowGap`) ; un autre lien qui passe dans cet intervalle,
  entre la pointe de la flèche et la forme, la croise à l’écran, sans que la recherche le compte. Ces croisements
  cachés accompagnent souvent un lien qui frôle une forme : sans eux, la passe refusait tous ses mouvements. La
  recherche garde le comptage sans prolongement (l’utiliser partout faisait passer la démo de 4,7 à 18 s) ; le
  dégagement et le **bilan** comptent les croisements visibles.

Mesures (2026-12-12) : démo, 2 → 0 lien trop près, 0 croisement, 3 s ; analyse d’ArchiViewer, 3 → 1 lien trop près et
7 → 5 croisements visibles (dans l’application, textes mesurés par WPF : 5 → 0 et 10 → 9).

## Finition : raccourcissement des liens

La recherche ne regarde pas la longueur des liens : une forme peut rester loin de ses voisines, avec de longs liens
qui traversent le diagramme. Une passe de finition (`Search/LinkPullSearch`), juste après le dégagement, **tire chaque
forme par ses liens**, comme une sphère molle qui pousse les formes sur son passage (`Simulation/PullSimulation` ;
feuilles seules le 2026-12-17, puis toutes les formes) :

- **Formes tirées** : corps mobiles dont un lien dépasse `LinkRestLength` (160 px) de bord à bord (satellites
  compris). Une forme d’un groupe n’est tirée que par ses voisines du même groupe. Ordre : des **moins reliées aux plus
  reliées** (les plus reliées sont d’ordinaire au centre), puis de la plus éloignée à la plus proche ; `PullRounds` (3)
  tours au plus, tant qu’un lien raccourcit.
- **Tirage** : chaque lien plus long que `PullTargetGap` (80 px) est un ressort qui tire en proportion de son excès
  (le plus long l’emporte) ; la force totale est bornée (`PullForce` 4, vitesse `PullMobility` 1,5, pas de `PullStep`
  6 px au plus, `PullIterations` 200 pas au plus). La forme glisse vers l’équilibre de ses ressorts (une feuille va
  jusqu’à 80 px de sa voisine).
  - **Poussée** : une forme touchée (à moins de `PullContactGap`, 30 px, ou de son écart de départ s’il est plus
    petit) est poussée et peut en pousser d’autres jusqu’à la profondeur `PullPushDepth` (illimitée par défaut) ; au-delà, c’est un mur.
    Une forme poussée est retenue par un ancrage faible (`PullAnchorStiffness`) vers sa place au début du tirage.
  - **Balayage**, pour chaque lien qui tire : les formes du couloir, à moins de `PullSweepReach` (60 px) devant la
    forme tirée, s’écartent sur le côté avant qu’elle les touche ; au-delà, le lien seul écarte les formes qu’il frôle
    et contourne l’obstacle (la forme tirée reçoit la moitié de la réaction).
  - Les voisines et les formes jamais touchées ne bougent pas : le reste du diagramme est intact.
- **Gain mesuré sur tout le diagramme** : le *coût des longueurs* (`LengthCost`) est la somme, sur tous les liens, de
  e² / (2 × `LinkRestLength`), où e est l’écart au-delà de 80 px. Un lien qui dépasse de 160 px compte pixel pour
  pixel ; plus long, il compte davantage : deux liens moyens valent mieux qu’un très long et un court (choix de
  l’utilisateur, « pénaliser les longs liens »). Une forme poussée qui éloigne ses propres liens réduit donc le gain ; un
  lien peut s’allonger si l’ensemble y gagne.
- **Réparation** : chaque image qui raccourcit assez les liens est d’abord réparée (`OverlapRemover` : formes
  écartées, libellés dégagés), puis jugée. Sans elle, une forme poussée écrasait souvent le libellé d’un lien voisin et
  l’image était refusée. Les tracés construits pour la réparation servent au jugement quand elle n’a rien déplacé.
- **Là où ça coince** : le tirage est noté tous les `PullFrameInterval` (5) pas ; on garde l’image la plus avancée
  qui n’ajoute ni **liens superposés** (règle la plus forte, choix de l’utilisateur : `CountLinkOverlaps`, voir
  ci-dessous), ni chevauchement (formes ou libellés), ni lien sous une forme, ni croisement (compté par la recherche ou
  visible), ni lien trop près d’une forme, et réduit le coût des longueurs d’au moins `PullMinimumGain` (24 px). Le coût pondéré
  hors déplacement peut monter de `PullCostPerPixel` (0,5) par pixel gagné, `PullMaximumCostRise` (100) au plus :
  un peu d’espacement peut être perdu, jamais l’entrée dans un autre groupe (150). Le déplacement depuis la
  disposition de l’utilisateur ne compte pas dans cette passe.
- **Dernier recours**, pour une forme reliée à une seule autre : si aucune image ne convient, elle saute au bord de sa
  voisine (`LeafJumpTargets` : la direction actuelle puis 16 directions, écarts `LeafGaps` 80, 120, 160 px), avec les
  mêmes règles.
- **Après le dégagement** : le tirage part de la disposition dégagée et n’ajoute aucun défaut, donc le dégagement reste
  acquis. Placé avant, il resserrait le diagramme et le dégagement ne parvenait plus à écarter certains liens (jusqu’à
  4 liens trop près de plus sur une analyse).
- **Quand** : seulement pour une nouvelle disposition ; la disposition de l’utilisateur gardée n’est que dégagée
  (une analyse rouverte, déjà optimisée, n’est donc pas raccourcie). `PullLinks = false` désactive la passe. Budget :
  `MaximumPullEvaluations` (240). Enregistrement : « Forme tirée par ses liens » (images du tirage), « Forme rapprochée
  de ses voisines », « Forme à un seul lien replacée » (saut).

Mesures (2026-12-17 ; démo et 8 variantes décalées, analyses de deux solutions et 3 variantes décalées de chacune ;
longueur des liens de bord à bord) :

| | Démo : liens en tout | Liens > 160 px | Analyses : liens en tout | Liens > 160 px |
|---|---|---|---|---|
| Sans la passe | 52 413 px | 159 | 41 197 px | 105 |
| Feuilles seules | 46 819 px | 113 | 41 197 px | 105 |
| Toutes les formes, excès total | 42 666 px (−19 %) | 93 | 37 100 px (−10 %) | 87 |
| Coût au carré, réparation | 38 678 px (−26 %) | 85 | 37 697 px (−8 %) | 99 |

Dernière ligne (2026-12-17, après la remarque de l’utilisateur sur « Supervision & alertes », restée loin du bus) : la
somme des plus longs liens de chaque cas de la démo passe de 3 908 à 3 602 px ; dans l’application, « Supervision &
alertes » vient entre « Bus d’événements » et « API Gateway ». Temps : démo 24 → 45 s sur 8 variantes, analyses
inchangées (58 s). Mesures du même jour : la réparation de toutes les images (même celles qui ne raccourcissent pas
assez) coûtait 58 s pour à peine mieux ; ne réparer que les images refusées pour un chevauchement gardait le temps
(33 s) mais perdait presque tout le gain. Essais écartés : poussée « molle » (la forme touchée ne reçoit qu’une part
de la poussée), formes reliées à la seule forme tirée emportées d’un bloc, place des libellés gardée au contact : pas
mieux, ou moins bien.

Version précédente, excès total (somme simple) :

Aucun croisement visible ni lien trop près ajouté (analyses : 11 → 10 et 7 → 6 croisements sur deux variantes). Le
lien le plus long peut s’allonger (430 → 490 px sur une variante), compensé ailleurs. Temps, mesuré en alternance :
+9 % sur la démo, +5 % sur les analyses. Sans budget, les liens raccourcissent encore de 1 à 2 %, pour 12 à 26 % de
temps en plus : le budget de 240 évaluations est gardé. Parcourir les images de la première à la dernière
(arrêt au premier refus) coûte moins d’évaluations mais raccourcit moins. La profondeur de poussée (2, 4 ou
illimitée) ne changeait rien aux feuilles ; des images plus espacées (tous les 10 pas) ou un couloir balayé jusqu’au
bout raccourcissaient moins.

**Liens superposés** (2026-12-17) : deux liens dont l’un court sur l’autre ne se croisent pas, et échappaient donc à
toutes les mesures (dans la démo, « Administration » longeait « Authentification » sous « API Gateway »).
`LinkFaults.Overlap` : un segment de l’un parallèle à un segment de l’autre, à moins de `OverlapDistance` (12 px, sous
les 16 px qui séparent deux extrémités écartées), sur plus de `OverlapLength` (8 px), hors du voisinage d’une forme
commune (`SharedEndTolerance`). Un seuil de 4 px laissait deux liens côte à côte à 9 px l’un de l’autre. Le tirage
n’en ajoute plus aucun.

Puis, le même jour, **partout** (choix de l’utilisateur) : `LayoutScore.Superposed`, comparé **avant** les
chevauchements, dans toute la recherche, l’affinage, le recuit (`AnnealingFaultCost`), le dégagement, le choix
d’appliquer et le bilan (« liens superposés : a → b », `LayoutReport.SuperposedBefore` / `After`, `LayoutFaults`,
`LayoutCost.SeriousFaults`). Avec le tracé de recherche, qui part du bord vers l’autre centre sans écarter les liens
d’une même forme, seules les paires sans forme commune comptent (les autres seront écartées au dessin).

| | Démo : liens en tout | Superposés à la fin | Croisements | Temps | Analyses : liens en tout | Superposés à la fin | Temps |
|---|---|---|---|---|---|---|---|
| Tirage seulement | 39 143 px | 1 | 1 | 52 s | 39 556 px | 41 | 64 s |
| Partout | 34 927 px | 0 (de 1 à 18 au départ) | 0 | 42 s | 51 567 px (+30 %) | 10 (de 75 au départ) | 59 s |

Les analyses (liens Manhattan nombreux) s’étalent pour séparer leurs liens : liens plus longs, 4 liens trop près
d’une forme au lieu de 2. Dans l’application, démo : « liens superposés : 18 → 0 ».

**Libellés qui se recouvrent** (2026-12-17, règle de l’utilisateur : « les libellés ne doivent pas se recouvrir »).
Au dessin, `EdgeLabelSpreading` fait glisser un libellé le long de son lien quand il en recouvrirait un autre déjà
placé (places essayées : 0,35, 0,65, 0,25, 0,75, 0,15, 0,85 de sa longueur ; écart de 2 px ; place sans forme ni autre
lien préférée). L’optimiseur voit ces places (le tracé dessiné passe par le même `Arrange`) et compte les libellés qui
se recouvrent encore parmi les **chevauchements** (`FindLabelPairs`), seulement avec le tracé dessiné : le tracé de
recherche n’écarte pas les libellés. Démo et 8 variantes : aucun libellé recouvert ; liens 34 927 → 35 834 px, un
croisement sur une variante, 2 liens trop près ; analyses inchangées (sans libellés). Deux liens très proches (les
deux liens de « Cache catalogue ») gardent un libellé traversé par l’autre trait : aucune place ne l’évite.

**Évolutions possibles** : tirer les deux extrémités d’un lien ensemble ; raccourcir aussi une disposition gardée ;
libellé traversé par un autre lien.

## Appliquer ou non

`IsWorthApplying` décide si le résultat vaut d’être appliqué :

- **Fautes prioritaires différentes** (liens superposés, chevauchements, liens sous une forme) : on applique si la nouvelle note est
  meilleure.
- **Fautes prioritaires égales** : on exige que le coût pondéré baisse d’au moins `MinimumImprovement` (25). Un
  diagramme déjà correct n’est pas bousculé pour un gain insignifiant.

Sinon, `Compute` renvoie des positions vides avec `LayoutReport.IsImproved = false`. Le bouton affiche alors
« Aucune meilleure disposition trouvée : le diagramme n’a pas été modifié ».

## Résultat

`LayoutResult(NodePositions, Report)` est calculé en arrière-plan (voir
[Édition et historique](edition-historique.md#traitements-en-arrière-plan-diagramviewmodelbackgroundcs)). Il contient :

- les positions : les coins supérieurs gauches de **toutes** les formes, avec X et Y ≥ 0 grâce au décalage
  d’ensemble ;
- le rapport : `IsImproved`, croisements visibles avant et après, chevauchements, liens sous une forme et liens trop
  près d’une forme (`EdgesNearShapesBefore` / `After`) avant et après.

Points d’attache fixés par l’utilisateur (`Evaluation/AnchorPruning`) : le modèle les garde pendant la recherche (les
points de passage sont effacés). Dans la disposition retenue, chaque extrémité fixée est essayée en automatique (puis
les deux ensemble) ; le point est effacé si cela retire un recouvrement, un lien sous une forme ou un croisement.
Les points restants sont rendus dans `LayoutResult.EdgeAnchors`.

`DiagramEditor.ApplyLayout` applique les positions, efface les points de passage et les points d’attache non gardés,
en **une** entrée d’historique.

## Réglages (`PhysicsLayoutOptions`)

`AddArchiViewerPhysicsLayout(options)` accepte un jeu de réglages personnalisé. Les valeurs par défaut ont été
ajustées sur `Demo-Plateforme-Reservation.json`.

| Groupe | Réglage | Défaut | Sens |
|---|---|---|---|
| Distances (px) | `Margin` | 50 | écart visé entre deux formes (cœur répulsif) |
| | `MinimumGap` | 16 | écart minimal garanti par `OverlapRemover` |
| | `LabelClearance` | 4 | écart minimal entre le cadre d’un libellé de lien et une forme |
| | `LinkRestLength` | 160 | longueur de repos d’un lien (bord à bord) |
| | `RepulsionRange` | 300 | portée de la répulsion faible |
| | `GroupSeparation` | 90 | écart minimal entre deux groupes |
| Raideurs | `ContactStiffness` | 0,5 | contact |
| | `LinkStiffness` | 0,06 | ressort des liens |
| | `RepulsionStrength` | 6 | répulsion faible |
| | `GroupStiffness` | 0,05 | cohésion des groupes |
| | `GroupSeparationStiffness` | 0,3 | séparation des groupes |
| | `BlockStiffness` | 0,01 | cohésion des familles |
| | `AnchorStiffness` | 0,02 | ancrage |
| | `FreeTextAnchorFactor` | 0,3 | réduction de l’ancrage des textes libres |
| | `EdgeClearanceStiffness` | 0,4 | dégagement des liens |
| Finition | `PullLinks` | vrai | raccourcir les liens trop longs |
| | `PullTargetGap` / `PullMinimumGain` | 80 / 24 | écart visé / baisse minimale du coût des longueurs (px) |
| | `PullForce` / `PullMobility` / `PullStep` | 4 / 1,5 / 6 | force du ressort / vitesse / pas maximal (px) |
| | `PullIterations` / `PullFrameInterval` / `PullRounds` | 200 / 5 / 3 | pas par tirage / pas entre deux images / tours |
| | `PullPushDepth` / `PullContactGap` / `PullAnchorStiffness` | illimitée / 30 / 0,02 | profondeur de poussée / écart de contact (px) / ancrage des formes poussées |
| | `PullSweepReach` | 60 | portée du balayage devant la forme tirée (px) |
| | `LeafGaps` | 80, 120, 160 | écarts du saut de dernier recours (px) |
| | `PullCostPerPixel` / `PullMaximumCostRise` | 0,5 / 100 | hausse du coût acceptée par pixel gagné / au plus |
| | `MaximumPullEvaluations` | 240 | évaluations au plus (images et sauts) |
| Budget | `Rounds` | 4 | tours au plus par départ |
| | `RelaxationIterations` | 250 | itérations par relaxation |
| | `SwapRelaxationIterations` | 20 | évolution après un échange |
| | `InitialTemperature` / `RefinementTemperature` / `FinalTemperature` | 40 / 15 / 0,5 | pas maximal (px) au premier tour, aux suivants, en fin de relaxation |
| | `RouteRefreshInterval` | 5 | itérations entre deux calculs des vrais tracés |
| | `MaximumObstacleEvaluations` / `MaximumSwapEvaluations` | 120 / 150 | essais au plus par départ |
| Longs déplacements | `MaximumRelocationEvaluations` / `RelocationCandidates` | 160 / 4 | relocalisations au plus par départ / places jugées par forme |
| | `MaximumBlockEvaluations` | 60 | déplacements de blocs au plus par départ |
| | `AnnealingSteps` | 120 | pas du recuit (0 : pas de recuit) |
| | `AnnealingStartTemperature` / `AnnealingEndTemperature` | 150 / 3 | température du recuit, en unités du coût pondéré |
| | `AnnealingFaultCost` | 400 | coût d’une faute prioritaire pour le recuit |
| | `AnnealingSeed` | 20261209 | graine du recuit (+ numéro du départ) |
| | `UseGlobalStarts` | vrai | départs par couches et en grille |
| Note | `CrossingWeight` | 100 | coût d’un croisement |
| | `SpacingWeight` | 1 | coût d’un pixel d’espacement manquant |
| | `GroupWeight` / `GroupIntrusionWeight` | 1 / 150 | groupes non distinguables / intrusion |
| | `BlockSpreadWeight` | 0,2 | étalement des familles |
| | `DisplacementWeight` | 0,05 | éloignement du départ |
| | `MinimumImprovement` | 25 | gain minimal pour appliquer |

## Mesures (diagramme de démonstration : 26 formes, 29 liens)

| | Avant | Après |
|---|---|---|
| Chevauchements | 0 | 0 |
| Liens sous une forme | 36 | 0 |
| Libellés sur une forme (comptés dans les chevauchements) | 15 (estimation) ; 11 (mesure WPF, dans l’application) | 0 |
| Croisements | 2 | 0 (4 sans les longs déplacements) |
| Durée | — | ≈ 1,8 s dans les tests, sur 24 cœurs |

Sur des cas construits (`LongMoveTests`), sans puis avec les longs déplacements : grille 4 × 4 mélangée, 2 et 5
croisements → 0 ; deux familles dont l’une est à l’envers, 3 → 0.

## Avancement

`Compute` reçoit un `IProgress<LayoutProgress>` facultatif. `Search/SearchProgress` est partagé par les départs
parallèles :

- chaque départ, recherche ou affinage, compte `Rounds + 1` étapes : ses tours, puis le recuit ; un départ qui s’arrête tôt ajoute d’un
  coup les tours qu’il saute. La fraction ne recule donc jamais et vaut 1 à la fin ;
- les défauts publiés (`LayoutFaults` : chevauchements, liens sous une forme, croisements) sont ceux du meilleur
  départ jusqu’ici, comparés dans l’ordre de priorité ; ceux du départ sont publiés avec ;
- la publication se fait sous un verrou, dans l’ordre ; elle ne fait que lire et ne change pas le résultat (le
  calcul reste déterministe).

Le voile « occupé » affiche la barre et une ligne comme « Croisements de liens : 11 → 12 ; liens sous une forme :
9 → 0 » (`LayoutCommand.DescribeProgress`) : on y voit le moteur accepter un croisement de plus pour dégager les
liens.

## Enregistrement du calcul

Sur demande (`LayoutRecording`, passé par `LayoutCommand` à chaque optimisation), le moteur garde de quoi rejouer
son calcul (`PhysicsLayoutEngine.Recording.cs`, `Recording/TrackRecorder`) :

- une **piste** par départ (`depart-n`), par affinage (`affinage-n`, rattaché au départ retenu) et la finition ;
- une **image** (copie des positions) au début, toutes les 25 étapes de relaxation (`RecordedStages.RelaxationInterval`)
  et à chaque mouvement gardé par une recherche ; l’itération compte les étapes de relaxation et les essais évalués ;
- après le calcul, au plus 60 images par piste (`FrameThinning` : début, fin, changements de fautes graves et
  d’étape d’abord), notées en parallèle : les départs avec le **tracé de recherche** (la mesure qui a choisi le
  départ, pour que le départ retenu soit bien le meilleur), l’affinage et la finition avec le tracé dessiné
  (`LayoutTrack.Measure`).

En direct (`LayoutRecording.Live`), chaque image dont la note est déjà connue est publiée aussitôt
(`LayoutLivePoint`) ; la disposition de départ de chaque piste est notée pour cela (une évaluation de plus par
piste). L’enregistrement ne fait que lire le modèle : le résultat est identique avec ou sans lui
(`PhysicsLayoutRecordingTests`). Coût mesuré : négligeable sur la démo (≈ 2,1 s), ≈ +7 % sur une analyse de
16 formes.

## Limites connues

- **Coût quadratique.** Le calcul est en O(n²) par itération (toutes les paires de formes), et l’évaluation en
  O(liens² + liens × formes). Au-delà de quelques centaines de formes, il faudra une grille spatiale ou un arbre de
  Barnes-Hut.
- **Croisements contre liens sous une forme.** Le moteur élimine d’abord les liens qui passent sous une forme et
  peut, pour cela, ajouter des croisements. Exemple dans l’application, où les textes sont mesurés par WPF :
  4 → 6 croisements, mais 35 → 0 liens sous une forme. Le bilan le montre :
  `LayoutReport.OverlapsBefore` / `EdgesThroughShapesBefore`.
- **Tracés réinitialisés.** Les points de passage réglés des liens sont effacés : chaque lien revient à son tracé
  automatique, qui n’aurait plus de sens après déplacement.
- **Pas d’optimum global garanti.** Les longs déplacements et le recuit explorent beaucoup plus loin, mais
  minimiser les croisements est un problème NP-difficile : le résultat reste le meilleur trouvé dans le budget.
- **Durée.** Les longs déplacements doublent à peu près le temps de calcul. Chaque mécanisme se désactive par son
  budget (0) ou par `UseGlobalStarts = false`. Durées mesurées le 2026-12-12, sur 24 cœurs, avec le ramasse-miettes
  serveur :

  | Diagramme | Durée |
  |---|---|
  | démonstration (26 formes, 29 liens) | 1,8 s |
  | analyse de la solution ArchiViewer | 3,8 s |
  | graphe de dépendances généré, 12 formes, départ désordonné | 6,4 s |
  | graphe de dépendances généré, 30 formes, départ désordonné | 69 s |
  | dessin généré, 18 formes, liens en spline | 12 s |

  Les graphes denses au départ désordonné restent longs : presque tous leurs liens sont en faute, et chaque
  arrangement essaie de nombreux chemins. Sur une machine à peu de cœurs, compter 2 à 4 fois plus.

## Tester et régler

- **Tests** : `tests/ArchiViewer.Tests/Layout/PhysicsLayoutEngineTests.cs` couvre la matrice, la géométrie,
  l’évaluation, le modèle (satellites), et le moteur :
  - chevauchements, liens sous une forme, croisement défait par échange ;
  - textes collés, groupes distincts ;
  - absence de modification d’un diagramme déjà correct ;
  - déterminisme, coordonnées positives ;
  - démonstration, annulation.

  `LongMoveTests.cs` couvre les longs déplacements : grille mélangée, famille à l’envers, chaque mécanisme seul,
  transformations de blocs, départ par couches, ordre des départs, suite pseudo-aléatoire.
- **Diagnostics** : `PhysicsLayoutDiagnostics.cs` ne fait rien sauf si la variable d’environnement
  `ARCHIVIEWER_LAYOUT_SVG` est définie. Elle indique un dossier :
  - `Diagnostic_Demo` y écrit `avant.svg` et `apres.svg` ;
  - `Diagnostic_Reglages` compare des variantes de réglages (croisements, durée, déplacement moyen).

```powershell
$env:ARCHIVIEWER_LAYOUT_SVG = "$env:TEMP\layout"; mkdir $env:ARCHIVIEWER_LAYOUT_SVG -Force
dotnet test .\tests\ArchiViewer.Tests --filter "FullyQualifiedName~PhysicsLayoutDiagnostics" --logger "console;verbosity=detailed"
```
