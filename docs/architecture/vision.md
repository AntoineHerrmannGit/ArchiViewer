# Vision, principes et décisions

Ce document s’adresse à qui doit faire évoluer ArchiViewer sur plusieurs années : architecte, responsable
technique, futur mainteneur. Il explique **pourquoi** l’application est construite ainsi. Le **comment** est décrit
dans la [documentation technique](../technique/architecture.md).

## Ce qu’est ArchiViewer

ArchiViewer est un **éditeur de diagrammes d’architecture**, léger et local :

- des formes, des liens et des groupes sur un canevas ;
- un format de fichier ouvert et lisible (JSON) ;
- des exports vers d’autres outils (Graphviz, images) ;
- une aide à la mise en page qui **respecte l’intention de l’auteur**.

Ce n’est ni un outil de modélisation formelle (UML, C4, ArchiMate), ni un outil collaboratif en ligne.

Ce positionnement a une conséquence de fond : le diagramme porte souvent une signification **que ses données ne
contiennent pas**. Une forme placée en haut à gauche, deux colonnes qui suggèrent deux couches, un titre posé sur
une forme : rien de cela n’est écrit dans le JSON. D’où le principe 4.

## Principes

1. **Le cœur est indépendant de l’interface.**
   - Domain, Geometry, Editing, Layout, Persistence et Settings ne connaissent pas WPF.
   - Presentation contient les ViewModels mais pas WPF.
   - Ce qui est testable est testé sans fenêtre, et une autre interface (Avalonia, web, ligne de commande) pourrait
     réutiliser tout le cœur.
2. **Un seul point d’écriture.** Toute modification passe par `DiagramEditor`, qui garantit les invariants et
   alimente l’historique. Aucun ViewModel ne modifie le document directement.
3. **Format unique et strict.**
   - On ne charge jamais un fichier à moitié.
   - On n’écrit jamais un document invalide.
   - Un seul format est accepté, sans version ni conversion d’anciens fichiers.
4. **L’automatisme respecte l’auteur.**
   - L’optimiseur déplace les formes en restant proche de la disposition d’origine.
   - Il garde les textes attachés et les groupes reconnaissables.
   - Il n’applique rien s’il ne fait pas nettement mieux, et un seul Ctrl+Z l’annule.
5. **Déterminisme.** Un même diagramme donne toujours le même résultat : le seul hasard est une suite
   pseudo-aléatoire à graine fixe (recuit de l’optimiseur), et le budget est compté en
   itérations plutôt qu’en durée. Les résultats sont ainsi reproductibles d’une machine à l’autre, et les tests
   stables.
6. **Extension par ajout.** Tracés de liens, exports et moteurs de mise en page sont des collections
   injectées. Ajouter une variante ne modifie pas le code existant.
7. **Français partout**, dans le code, les commentaires et l’interface. Le public et l’équipe sont francophones, et
   un vocabulaire unique évite les traductions approximatives entre le code et l’interface.

## Décisions structurantes

| Décision | Alternatives écartées | Raison |
|---|---|---|
| Projets atomiques par responsabilité (Domain / Core / Services / GUI) | un seul projet WPF (état d’origine) | dépendances visibles et contrôlées par le compilateur ; tests sans WPF |
| MVVM avec CommunityToolkit.Mvvm **sans** générateurs de source | générateurs `[ObservableProperty]` | code explicite, lisible sans outillage, débogage simple |
| Injection par `AddArchiViewerXxx()` et `TryAdd…` | conteneur configuré au centre, ou `new` partout | chaque projet déclare lui-même ses services ; les tests remplacent ce qu’ils veulent |
| Historique par **instantanés** du document | pattern Commande (opérations inverses) | aucun risque d’inverse incorrect ; mémoire maîtrisée (100 entrées, images partagées) ; suffisant pour des diagrammes de quelques centaines d’éléments |
| Géométrie calculée hors WPF | géométries WPF directement | le même tracé sert au dessin, à l’édition et à l’évaluation de la mise en page |
| Un `DiagramEditor` par onglet, apparence partagée | un éditeur global qui change de document | onglets indépendants (historique, zoom) ; fermeture propre |
| Écriture atomique de tous les fichiers | écriture directe | une coupure ne corrompt jamais un diagramme |
| Mise en page **physique** en plan continu | grille, ou algorithmes hiérarchiques (Sugiyama) | une grille produit des diagrammes « carrés » ; les algorithmes hiérarchiques imposent une structure et ignorent la disposition de l’auteur |
| Familles par **permutation** de la matrice d’adjacence | partitionnement spectral, modularité | simple, déterministe, sans calcul numérique fragile ; idée proposée par l’utilisateur |
| Traitements longs **en arrière-plan**, diagramme verrouillé, application libre | interface bloquée ; ou diagramme modifiable pendant le calcul | l’utilisateur garde toujours la main ; verrouiller seulement le diagramme concerné évite toute fusion entre le résultat et des modifications concurrentes |
| Évaluation avec le **vrai** tracé des liens | segments de centre à centre | un lien courbe ou Manhattan peut passer sous une forme qu’une droite éviterait |
| Plusieurs départs déterministes en parallèle | un seul départ, ou départs aléatoires | le système est chaotique ; plusieurs départs rendent le résultat robuste, sans perdre la reproductibilité |
| Essais évalués en parallèle, relus dans l’ordre (`TrialWorkers`) | essais l’un après l’autre ; ou parallélisme « au premier qui finit » | 2 à 4 fois plus rapide sur plusieurs cœurs, avec un résultat identique quel que soit le nombre de cœurs |
| Ramasse-miettes serveur dans l’application | ramasse-miettes « poste de travail » (défaut) | les fils de calcul allouent beaucoup ; le défaut les arrêtait tous à chaque collecte (deux fois plus lent) ; coût : ≈ 20 Mo |
| Une seule mesure des défauts des liens (`LinkFaults`) | une mesure par composant | le dessin, l’arbre et le physique comptent les mêmes croisements : ce que l’optimiseur corrige est ce que l’utilisateur voit |
| Tracé des liens calculé ensemble (arrangement), avec un cache par arrangement | chaque lien tracé seul | écarter, dénouer et choisir un chemin demandent de voir tous les liens ; le cache rend ces essais abordables sans état durable à invalider |
| Format unique, sans version ni migration (2026-12-09) | numéro de version et conversions | une seule chose à valider ; les fichiers de l’utilisateur sont convertis une fois lors d’un changement de format |
| Grands types en classes partielles par thème | grandes classes d’un seul tenant ; ou découpage en nombreuses petites classes | un fichier par thème se lit d’un bloc, sans multiplier les dépendances entre objets |

## Dette et risques connus

| Sujet | État | Piste |
|---|---|---|
| Complexité de la mise en page | O(n²) par itération | grille spatiale ou Barnes-Hut au-delà de ~300 formes |
| Graphes denses au départ désordonné | ≈ 70 s pour 30 formes très reliées (24 cœurs) : presque tous les liens sont en faute et chaque arrangement essaie beaucoup de chemins | réduire le nombre d’arrangements dessinés pendant l’affinage, ou les chemins essayés par lien ; ces pistes changent les résultats et demandent une mesure de qualité |
| Ajustements manuels des liens | effacés par l’optimisation | les conserver quand les extrémités bougent peu, ou les recalculer relativement |
| Interface non testée automatiquement | vérification manuelle | tests d’interface (FlaUI) sur quelques parcours critiques |
| Groupes dans l’arbre de dépendances | ignorés : les membres d’un groupe peuvent être à des étages différents | rapprocher les membres d’un groupe dans chaque étage |
| Étages très larges | un étage reste une seule ligne | replier un étage trop large, ou laisser le choix de l’orientation |

## Évolutions possibles

Elles sont classées par rapport effort/valeur estimé.

1. **Optimisation partielle.** Le calcul se fait déjà en tâche de fond ; il reste à optimiser la **sélection
   seulement**, les autres formes restant fixes. C’est simple dans le modèle actuel : il suffit de marquer des
   corps comme immobiles.
2. **Liens ancrés.** Fait (2026-12-12) : points d’attache choisis par l’utilisateur (côté et rang), enregistrés dans
   le format ; le moteur physique les garde s’ils ne nuisent pas.
3. **Routage évitant les obstacles.** En partie fait : un lien Manhattan qui passe sous une forme ou croise d’autres
   liens choisit un autre chemin parmi 16 (L, U, détours). Un vrai routeur de contournement (chemin le plus court
   dans une grille d’obstacles) reste possible.
4. **Bibliothèques de formes.** Fait : quatre bibliothèques fournies (`ArchiViewer.ShapeLibrary`) ; « Formes de base »
   crée les types de forme géométriques, les trois autres des formes « Icône » (logo vectoriel sans cadre, titre
   dessous). La boîte à outils les présente toutes de la même manière (2026-12-13). Suite possible : bibliothèques personnelles
   (« Enregistrer comme modèle », fichiers dans `%AppData%`) ; le contrat `IShapeLibrary` le permet sans reprise.
5. **Comprendre l’optimiseur.** Fait (2026-12-16) : relecture animée du calcul, courbes de coût par départ, en
   direct et après coup. Suite possible : relire aussi l’arbre de dépendances en direct, ou exporter la relecture
   en vidéo.
6. **Export SVG** vectoriel. Il s’ajoute comme un nouvel `IDiagramExporter` ; la géométrie hors WPF est déjà
   disponible.
7. **Interface multiplateforme.** Le cœur ne dépend pas de WPF : une interface Avalonia réutiliserait Presentation
   presque tel quel. Seules les vues et les services d’interface sont à réécrire.
8. **Collaboration.** Le format JSON et l’historique par instantanés se prêtent à un « diff » de diagrammes. Une
   fusion de modifications concurrentes demanderait des identifiants stables, qui existent déjà, et une stratégie
   de résolution des conflits.

## Glossaire

Le vocabulaire du projet (forme, lien, arrangement, départ, essai, satellite…) est défini dans le
[glossaire](../technique/glossaire.md).
