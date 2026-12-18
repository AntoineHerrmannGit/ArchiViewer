# Glossaire

Le vocabulaire est le même dans l’interface, dans le code et dans cette documentation. Pour chaque terme : son sens,
puis le type ou le fichier où il vit.

## Diagramme

| Terme | Sens | Dans le code |
|---|---|---|
| **Diagramme** | Le document d’un onglet : titre, nature, formes, liens | `DiagramDocument` |
| **Nature** | « Dessin » (libre) ou « Dépendances » (aucun cycle permis) | `DiagramKind` |
| **Forme** | Élément du canevas : rectangle, ellipse, losange, triangle, hexagone, octogone, parallélogramme, cylindre, document, nuage, texte, note ou icône | `DiagramNode`, `DiagramShapeKind` |
| **Contour** | Tout ce que la géométrie et le rendu savent d’un type de forme : dessin, contour où s’arrêtent les liens, défauts | `ShapeOutline`, `ShapeOutlines.For` |
| **Contour proportionnel** | Contour défini par son seul tracé, qui suit la taille de la forme | `ProportionalOutline` |
| **Note** | Forme à deux zones : un titre et un texte, séparés par un trait facultatif | `Body`, `ShowBodySeparator`, `NoteLayout` |
| **Icône** | Forme sans cadre : un logo vectoriel (tracé dans un carré de 24 × 24) et un titre dessous | `DiagramNode.Icon`, `IconLayout` |
| **Lien** | Relation dessinée d’**une** source vers **une** cible | `DiagramEdge` |
| **Source, cible** | Les deux formes d’un lien ; dans un diagramme de dépendances, la source dépend de la cible | `SourceId`, `TargetId` |
| **Cycle** | Suite de liens qui revient à son départ ; refusée dans un diagramme de dépendances | `DependencyGraph.FindCycle` |
| **Groupe** | Formes qui partagent un `GroupId` (deux au moins) ; ce n’est pas un objet à part | `DiagramNode.GroupId` |
| **Plan** | Ordre de superposition commun aux formes et aux liens | `LayerOrder`, `LayerOrdering` |

## Tracé des liens

| Terme | Sens | Dans le code |
|---|---|---|
| **Routage** | Type de tracé d’un lien : droit, Manhattan (segments horizontaux et verticaux) ou spline (courbe) | `EdgeRouting`, `IEdgeRouter` |
| **Tracé automatique** | Tracé calculé à chaque dessin, sans point réglé par l’utilisateur | `Waypoints` vide |
| **Point de passage** | Point réglé du tracé (0 à 4) : coin d’un Manhattan, point d’une spline | `DiagramEdge.Waypoints` |
| **Poignée** | Petit carré du lien sélectionné qui déplace un segment ou un point | `EdgeEditHandle` |
| **Point d’attache** | Endroit fixé où un lien touche sa forme : un côté et un rang (0 au milieu, ± 1 tous les 32 px) | `EdgeAnchor`, `SourceAnchor`, `TargetAnchor` |
| **Piste** | Segment du milieu d’un lien Manhattan en Z | `EdgeEndOffsets.Track` |
| **Jambe** | Segment d’un lien Manhattan relié à une forme | `ManhattanEdgeRouter.Legs` |
| **Sortie droite** | Longueur minimale (24 px) d’une jambe avant le premier coin | `ManhattanPaths.ExitLength` |
| **Chemin** | Côté de départ et côté d’arrivée d’un lien Manhattan (16 possibilités : I, Z, L, U, détours) | `ManhattanPath` |
| **Forme d’un lien** | Résultat du tracé : figure, flèches, libellé, poignées | `EdgeShape` |
| **Décalages** | Ce que l’arrangement change pour un lien : point visé à chaque bout, piste, chemin | `EdgeEndOffsets` |
| **Arrangement** | Calcul de **tous** les liens ensemble : écartement, dénouage, pistes, choix du chemin | `IEdgeShapeBuilder.Arrange`, `EdgeEndSpreading` |
| **Écartement** | Répartition, tous les 32 px, des extrémités qui arriveraient au même endroit d’une forme | `EdgeEndSpreading` |
| **Point attracteur** | Milieu du côté (ou centre visé) : une extrémité y est exactement, ou à 32 px au moins | `EdgeEndSpreading.Attraction` |
| **Groupe d’extrémités** | Extrémités écartées ensemble sur une même forme | `SpreadCluster`, `SpreadEnd` |
| **Dénouage** | Échange des places de deux liens d’un même côté qui se croisent | `EdgeEndUntangling` |
| **Pistes séparées** | Pistes de Z qui se superposeraient, écartées de 28 px | `ManhattanTrackSpreading` |
| **Choix du chemin** | Un lien Manhattan en faute essaie les autres chemins | `ManhattanPathChoice` |
| **Mémoire figée** | Ordre des extrémités et chemins gardés pendant un glissement, pour que rien ne saute | `EdgeLayoutMemory` |
| **Tracé dessiné** | Le tracé affiché : extrémités sur le contour réel, arrangement complet | `EdgeShapeBuilder` |
| **Tracé de recherche** | Tracé simplifié (extrémités sur le rectangle englobant, sans arrangement) utilisé au début de l’optimisation | `SearchEdgeShapeBuilder`, `SearchShapes` |

## Défauts mesurés

Ils sont mesurés partout par les mêmes règles : `LinkFaults`.

| Terme | Sens |
|---|---|
| **Chevauchement** | Deux formes qui se recouvrent, ou un libellé de lien à moins de 4 px d’une forme |
| **Lien sous une forme** | Lien qui entre dans une forme qui n’est pas l’une de ses extrémités (contour réduit de 2 px) |
| **Croisement** | Deux liens qui se croisent, hors d’une forme qu’ils partagent ; compté une fois par paire |
| **Croisement visible** | Croisement compté avec les liens prolongés jusqu’au contour de leurs formes (ce que voit l’utilisateur, pointe de flèche comprise) |
| **Lien trop près** | Lien à moins de 12 px d’une forme qui n’est pas l’une de ses extrémités |
| **Lien en faute** | Lien qui a au moins un de ces défauts |

## Mise en page (optimiseurs)

| Terme | Sens | Dans le code |
|---|---|---|
| **Moteur de mise en page** | Calcul qui rend de nouvelles positions (et éventuellement des tracés) pour un diagramme | `ILayoutEngine` |
| **Moteur conseillé** | Celui que « Optimiser » utilise par défaut : physique pour un dessin, arbre pour des dépendances | `IsRecommendedFor`, `RecommendedFor` |
| **Bilan** | Défauts avant et après, affichés dans la barre d’état | `LayoutReport`, `LayoutCommand.Describe` |
| **Corps** | Une forme vue par le moteur physique : un rectangle repéré par son centre | `LayoutModel` |
| **Satellite, porteuse** | Texte relié à une forme (sa porteuse), qui la suit exactement | `LayoutModel.Owner` |
| **Ancrage** | Point vers lequel un ressort tire chaque corps : sa position de départ | `AnchorX`, `AnchorY` |
| **Famille** | Formes très reliées entre elles, trouvées en réordonnant la matrice d’adjacence | `AdjacencyOrdering` |
| **Note** (d’une disposition) | Défauts comparés dans l’ordre : chevauchements, puis liens sous une forme, puis coût pondéré | `LayoutScore` |
| **Coût pondéré** | Somme des défauts secondaires : croisements ×100, groupes, familles, éloignement du départ | `LayoutScore.Weighted` |
| **Départ** | Une exécution complète de la recherche, avec ses réglages et sa disposition initiale (7 au début, 4 à l’affinage) | `StartPlan`, `StartSearch` |
| **Tour** | Dans un départ : relaxation des forces, puis recherches locales | `StartSearch.Run` |
| **Essai** | Un mouvement, suivi d’une courte stabilisation et d’une note ; gardé s’il améliore | `Trial`, `TrialWorker` |
| **Espace d’essai** | Copie du modèle, simulation et évaluateur propres à un fil, pour évaluer des essais en parallèle | `TrialWorker`, `TrialWorkers` |
| **Instantané** | Copie des positions et des ancrages, pour revenir en arrière ou passer d’un fil à l’autre | `LayoutSnapshot` |
| **Recuit** | Recherche qui accepte parfois un mouvement moins bon, de moins en moins souvent, pour sortir d’un minimum local | `AnnealingSearch` |
| **Affinage** | Seconde phase : reprise de la meilleure disposition avec le tracé dessiné | `PhysicsLayoutEngine.Refine` |
| **Dégagement** | Dernière passe : éloigner les liens trop près d’une forme | `ClearanceSearch` |
| **Feuille** | Forme reliée à une seule autre ; dernier recours du raccourcissement : saut au bord de sa voisine | `LeafJumpTargets` |
| **Raccourcissement des liens** | Finition : chaque forme dont un lien est trop long est tirée par ses liens, en poussant les formes sur son passage | `LinkPullSearch`, `PullSimulation` |
| **Enregistrement** | Ce que le moteur garde de son calcul pour la relecture : pistes, images, chemin retenu | `LayoutRecording`, `LayoutTrace` |
| **Piste** (relecture) | Suite d’images d’un départ, d’un affinage ou de la finition | `LayoutTrack`, `LayoutTrackKind` |
| **Image** | Une disposition enregistrée : itération, étape, positions, note (fautes graves, croisements, coût) | `LayoutFrame`, `LayoutCost` |
| **Fautes graves** | Chevauchements et liens sous une forme : ce que les moteurs corrigent avant tout | `LayoutCost.SeriousFaults` |
| **Courbes en direct** | Graphique des notes publiées pendant le calcul, sous le voile « occupé » | `LayoutLivePoint`, `LiveCostCurves` |
| **Relecture** | Animation de la dernière optimisation, avec le graphique des coûts de chaque piste | `ReplaySession`, `OptimizationReplayViewModel` |
| **Étage** | Dans l’arbre de dépendances : une ligne de formes ; un lien va d’un étage vers un étage inférieur | `FloorAssignment` |

## Édition et interface

| Terme | Sens | Dans le code |
|---|---|---|
| **Éditeur** | Seul objet qui modifie un diagramme ; garantit les invariants et l’historique | `DiagramEditor` |
| **Aperçu** | Modification pendant un geste, sans entrée d’historique | méthodes `Preview…` |
| **Entrée d’historique** | Instantané du document après une action ; Ctrl+Z revient à la précédente | `DiagramHistory` |
| **Traitement exclusif** | Calcul long en arrière-plan sur une copie du document, diagramme grisé | `DiagramViewModel.RunExclusiveAsync` |
| **Onglet vierge** | Onglet sans contenu ni historique, remplacé par le prochain fichier ouvert | `DocumentViewModel.IsPristine` |
| **Page d’accueil** | Contenu d’un nouvel onglet : tuiles et fichiers récents | `StartPageViewModel`, `IStartAction` |
| **Analyse** | Diagramme produit à partir d’une source extérieure (une solution .NET) | `ICodeAnalyzer`, `AnalysisResult` |
| **Bibliothèque de formes** | Groupe de tuiles de la section « Formes » : « Formes de base » (un modèle par type de forme) ou icônes | `IShapeLibrary`, `ShapeTemplate`, `BasicShapesLibrary` |
| **Modèle** | Tuile d’une bibliothèque : une vignette, un nom, et la forme qu’elle crée | `ShapeTemplate`, `IconTemplate`, `BasicShapeTemplate` |
| **Valeurs par défaut** | Taille, contour et texte d’une nouvelle forme selon son type | `DiagramNodeFactory` |
