# Moteur « Arbre de dépendances »

Projet `src/Core/ArchiViewer.Layout.Layered`. C’est le moteur conseillé pour les diagrammes de **dépendances**
(`DiagramKind.Dependencies`, produits par l’analyse d’une solution). Il reste disponible pour un dessin, par le menu
du bouton « Optimiser le diagramme ».

## Ce qu’il garantit

| Règle | Comment |
|---|---|
| Aucune dépendance circulaire | `DependencyGraph.FindCycle` ; un cycle lève une `LayoutException` qui le cite (« A → B → A ») |
| Un arbre en étages | les projets sans dépendance sont en bas, ceux dont personne ne dépend en haut |
| Deux projets dépendants (même indirectement) jamais au même étage | étage = longueur du plus long chemin de dépendances (`Ranking/FloorAssignment`) |
| Le moins de croisements possible | réduction heuristique, puis choix du tracé final le moins croisé |
| Aucun chevauchement de formes | écarts minimaux imposés dans chaque étage, étages séparés verticalement |
| Aucun lien sur ou sous une forme | liens tracés seulement entre les étages et dans des couloirs réservés |

Le sens des dépendances suit le lien : un lien fléché vers sa cible, ou sans flèche, fait dépendre la source de la
cible. Un lien à double flèche est une dépendance mutuelle, donc un cycle.

## Étapes (`LayeredLayoutEngine.Compute`)

1. **Étages** (`Ranking/FloorAssignment`) : 0 pour un projet sans dépendance, sinon un de plus que sa dépendance la
   plus haute. Un projet isolé est donc en bas.
2. **Graphe en étages** (`Model/LayeredGraph`) : chaque lien qui franchit plusieurs étages reçoit un **point de
   passage** (sommet de largeur nulle) à chaque étage franchi ; il est découpé en morceaux entre étages voisins.
3. **Ordre des étages** (`Ordering/CrossingReduction`), déterministe :
   - départs : ordre du document, ordre de la disposition actuelle, et `ShuffledStarts` ordres mélangés à graine
     fixe (24 par défaut) ;
   - balayages alternés vers le bas et vers le haut, chaque étage trié par la **médiane** des positions de ses
     voisins ;
   - **échanges** de voisins tant qu’ils retirent des croisements ;
   - **tamisage** : chaque sommet essaie toutes les places de son étage.
4. **Choix sur le tracé final** : chaque ordre candidat est placé, tracé, puis mesuré exactement
   (`Evaluation/LayoutQuality`, avec les règles communes `LinkFaults` : les mêmes croisements que le dessin et le
   moteur physique) ; le moins croisé l’emporte, le premier à égalité.
   - **Avancement** (`IProgress<LayoutProgress>`) : la recherche des ordres (étape 3) compte pour la première
     moitié, départ par départ ; le tracé des candidats pour la seconde, avec les défauts du meilleur tracé.
5. **Placement horizontal** (`Placement/HorizontalPlacement`, puis `Placement/ColumnPlacement`, voir plus bas) : l’ordre et les écarts (`NodeSpacing` entre formes,
   `EdgeSpacing` autour d’un point de passage) sont imposés. Chaque sommet se rapproche de la moyenne de ses voisins
   par **régression isotone** pondérée (`Placement/IsotonicRegression`), qui donne le meilleur compromis exact pour
   un étage. Les points de passage pèsent `DummyWeight` (8) fois plus, pour garder droits les liens longs.
6. **Tracé** (`Routing/ChannelRouter`) :
   - un lien part du **bas** de son projet et arrive en **haut** de sa dépendance ;
   - les points d’attache sont répartis régulièrement sur le bord, dans l’ordre des voisins ;
   - entre deux étages, un lien qui se décale prend une **piste** horizontale. Deux pistes qui se recouvriraient
     sont à des hauteurs différentes. Vers la droite, le lien qui part le plus à droite passe au-dessus ; vers la
     gauche, celui qui part le plus à gauche. Leurs tronçons verticaux ne coupent ainsi pas la piste de l’autre ;
   - l’espace entre deux étages grandit avec le nombre de pistes (`TrackSpacing`, au moins `MinFloorGap`).
7. **Dénouage des points d’attache** (`Routing/PortUntangling`), sur le tracé retenu : sur chaque bord, deux liens
   échangent leurs points d’attache si le tracé exact en est meilleur (toutes les paires jusqu’à 6 liens, les voisins
   au-delà ; trois tours au plus). Seul le morceau qui porte le décalage du lien peut changer de point d’attache :
   une colonne à l’aplomb de sa forme garde le sien, et un lien n’a toujours qu’un décalage. Mesure (2026-12-12) :
   aucun croisement retiré sur la solution ArchiViewer ni sur 10 graphes construits, car l’ordre des voisins évite
   déjà ces nœuds ; les croisements restants entre liens d’une même forme sont des pistes qui coupent la colonne
   d’un autre lien, loin de la forme. Coût : environ 0,1 s sur la solution ArchiViewer.
8. **Tracé automatique, lien par lien** (`Routing/AutomaticRouteChoice`) : les formes restent en place ; chaque lien,
   dans l’ordre du document, essaie le tracé Manhattan automatique du dessin (chemin choisi parmi I, Z, L, U,
   détours ; voir `geometrie-rendu.md`). Il le garde s’il n’ajoute ni recouvrement ni lien sous une forme, puis pas
   de croisement ; sinon il garde le tracé de l’arbre. Mesure (2026-12-12) : 29 liens sur 43 passent en automatique
   sur la solution ArchiViewer, croisements 36 → 29 (lignes croisées, hors formes partagées) ; sur 10 graphes
   construits, 402 liens sur 595, croisements 736 → 575. Coût : ≈ 1 s sur la solution ArchiViewer.
9. **Résultat** : positions des formes et `LayoutResult.EdgeRoutes`, les points de passage de chaque lien
   (extrémités exclues ; aucun pour un lien en automatique). L’éditeur les applique en une seule entrée d’historique
   (`DiagramEditor.ApplyLayout`) : chaque lien passe en Manhattan et suit ses points (`DiagramEdge.Waypoints`) ; les
   points d’attache sont effacés.

Les formes sont alignées par le haut dans leur étage. Les **groupes** ne sont pas pris en compte : leurs membres
peuvent être à des étages différents (aucun cadre n’est dessiné autour d’un groupe).

## Bilan

`LayoutReport` donne les croisements, chevauchements et liens sous une forme, avant et après, mesurés sur les tracés
réels. `IsImproved` est faux si la disposition calculée est déjà celle du diagramme.

Solution ArchiViewer (tous les projets) : 36 croisements après optimisation, aucun lien sous une forme, en moins de 0,2 s.
Avant le placement en colonnes, 29 croisements, mais 24 liens à plus de 3 points (jusqu’à 10). Dans l’application, avec les réglages par défaut de l’analyse : croisements 21 → 6, liens
sous une forme 17 → 0.

## Enregistrement du calcul

Sur demande (`LayoutRecording`), chaque départ de la réduction des croisements (`Recording/OrderRecorder`) garde ses
ordres d’étages : l’ordre initial, après échanges et tamisage, puis chaque balayage par médianes qui réduit les
croisements. Après le calcul, chaque ordre est placé et tracé (mis en cache par ordre), puis noté
(`LayeredLayoutEngine.Recording.cs`) ; la finition montre l’ordre retenu, les points d’attache dénoués et le
résultat. Le coût réduit est le nombre de croisements. Pas de courbes en direct : les ordres ne sont notés qu’après
le tracé, et le calcul dure moins d’une seconde. Coût mesuré : solution ArchiViewer 0,33 → 0,56 s.

## Réglages (`LayeredLayoutOptions`)

| Réglage | Défaut | Rôle |
|---|---|---|
| `Margin` | 40 | marge autour du diagramme |
| `NodeSpacing` | 40 | écart minimal entre deux formes d’un étage |
| `EdgeSpacing` | 20 | écart minimal autour d’un point de passage |
| `TrackSpacing` | 14 | écart entre deux pistes |
| `MinFloorGap` | 60 | hauteur minimale entre deux étages |
| `MaxSweeps`, `PatienceSweeps` | 40, 6 | balayages au plus, et sans amélioration avant l’arrêt |
| `ShuffledStarts` | 24 | départs mélangés supplémentaires |
| `PlacementPasses` | 12 | passes de placement horizontal |
| `DummyWeight` | 8 | poids d’alignement d’un point de passage |

## Placement en colonnes (`Placement/ColumnPlacement`)

Un lien a au plus quatre points de passage (`DiagramEdge.MaximumWaypoints`) ; un lien de l’arbre, qui part du bas et
arrive en haut avec un seul décalage, en a au plus deux. Après le placement libre (`HorizontalPlacement`, qui
guide les choix) :

1. **Coupure** : les points de passage d’un lien long au-dessus de la coupure sont rattachés à la source, ceux du
   dessous à la cible. La coupure retenue est celle où ils s’écartent le moins du placement libre.
2. **Blocs** : une forme et ses colonnes forment un bloc rigide ; chaque colonne est à l’aplomb de son point
   d’attache. Chaque étage est rangé par bloc (les colonnes se placent là où pend leur forme).
3. **Écarts** : deux blocs voisins dans un étage gardent leur écart minimal (`NodeSpacing`, `EdgeSpacing`). Le
   rangement par bloc rend ces contraintes sans cycle : une disposition existe toujours.
4. **Rapprochement** : 60 passes déplacent chaque bloc vers ses voisins reliés, dans les limites de ses écarts.

Mesures (solution ArchiViewer, puis graphes construits de 20 à 50 projets) : au plus 2 points par lien (jusqu’à 24
avant) ; 25 à 40 % de croisements en plus ; diagramme plus large (+ 30 % à + 120 %), mais moins haut (– 8 % à
– 42 %, moins de pistes).

## Points de passage et édition

- Comme tout lien Manhattan, chaque segment a une poignée qui le déplace ; les extrémités se raccrochent à angle
  droit aux formes.
- Les points sont recalculés depuis ceux du début du geste (`Editing/Routes/WaypointMove`), sans jamais en changer le
  nombre :
  - un clic sans déplacement (sélection) les laisse intacts ;
  - déplacer **les deux** extrémités d’un lien déplace tous ses points ;
  - n’en déplacer qu’**une** laisse la piste (segment du milieu) en place, repoussée seulement à 24 px de la forme ;
    l’angle voisin suit la forme le long de la piste. Si le tracé devient impossible (angle sous la forme), le lien
    revient au tracé automatique.
- Changer le tracé, les extrémités du lien, ou « Réinitialiser le tracé » efface les points.
- Une optimisation par le moteur physique les efface aussi.

## Limites

- La réduction des croisements est heuristique (le problème est NP-difficile) : le minimum n’est pas garanti.
- Deux tronçons verticaux de liens différents peuvent, rarement, tomber à la même abscisse.
- Un diagramme très large n’est pas replié sur plusieurs rangées : un étage reste une seule ligne.
