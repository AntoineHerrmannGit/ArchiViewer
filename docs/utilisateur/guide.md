# Guide d’utilisation

ArchiViewer sert à dessiner des diagrammes : des formes reliées par des liens, éventuellement regroupées et
annotées de textes. Il sait aussi **construire le diagramme des dépendances d’une solution .NET**. Chaque diagramme
est un fichier JSON. Plusieurs diagrammes peuvent être ouverts à la fois, chacun dans son onglet.

![ArchiViewer](../images/archiviewer-diagramme.png)

## L’écran

- **Barre de menus** : Fichier, Édition, Affichage, Paramètres, Astuces.
- **Boîte à outils** (à gauche) : contient les commandes suivantes.
  - Ajouter une forme.
  - Ajouter une forme d’une bibliothèque (serveur, base de données, file de messages, utilisateur…).
  - Choisir le sens et le tracé des liens, puis relier deux formes.
  - Grouper et dégrouper.
  - Passer au premier plan ou à l’arrière-plan.
  - Optimiser le diagramme.
  - Supprimer.
- **Canevas** (au centre) : la feuille de dessin. Elle s’agrandit d’elle-même quand le diagramme approche de ses bords.
- **Panneau des propriétés** (à droite) : réglages de l’élément sélectionné (forme, lien ou groupe).
- **Barre d’onglets** : un onglet par diagramme ouvert.
- **Barre d’état** (en bas) : titre du diagramme et dernier message (enregistrement, résultat d’une optimisation…).
  Quand une analyse a rencontré des problèmes, un lien (« 2 avertissements ») suit le message et les détaille.

## Page d’accueil

Un nouvel onglet s’ouvre sur la page d’accueil ; la boîte à outils et les propriétés y sont masquées.

- **Dessiner** : affiche un canevas vierge.
- **Analyser du code** : ouvre le dialogue d’analyse (voir plus bas).
- **Récents** : les 10 derniers éléments utilisés (diagrammes ouverts ou enregistrés, analyses), du plus récent au
  plus ancien. Un clic rouvre l’élément ; **clic droit › Supprimer de la liste** le retire de la liste sans toucher au
  fichier. Un fichier devenu introuvable est signalé, et ArchiViewer propose de le retirer.

Ajouter une forme depuis le menu ou un raccourci quitte aussi la page d’accueil.

## Analyser du code

**Fichier › Analyser du code…** ou la tuile **Analyser du code** ouvre un dialogue unique :

- **Source** : la solution (`.sln` ou `.slnx`), saisie ou choisie avec **Parcourir…**. La dernière source analysée
  est proposée.
- **Options .NET** :
  - paquets NuGet (tous, sans `System.*` ni `Microsoft.*`, aucun) ;
  - projets de tests ; projets référencés hors de la solution ;
  - frameworks cibles sous le nom des projets ;
  - grouper les projets par **dossier de solution** : les projets rangés dans un même dossier virtuel de la
    solution (au moins deux) forment un groupe ;
  - colorier les projets par **dossier de solution** : une couleur par dossier de premier niveau, de plus en plus
    soutenue dans ses sous-dossiers (5 niveaux) ; un projet à la racine reste bleu ;
  - nombre maximal de formes par rangée (4, 6, 8 ou 12) avant de passer à la rangée suivante.
- **Optimiser la disposition après l’analyse** : lance l’optimiseur sur le résultat (annulable par Ctrl+Z).

Dans le diagramme, chaque projet est une forme qui liste ses paquets NuGet sous son nom ; les liens, en tracé
Manhattan, vont d’un projet vers ceux dont il dépend.

Les choix sont mémorisés. L’analyse tourne en arrière-plan, comme l’optimisation ; **Annuler** la stoppe. Le
diagramme s’ouvre dans l’onglet de la page d’accueil, ou dans un nouvel onglet si l’onglet actif contient déjà un
diagramme. C’est un diagramme ordinaire : il se modifie, s’enregistre et s’exporte.

- **Reprendre une analyse** : fermer l’onglet (ou quitter l’application) mémorise son état, retouches comprises.
  La rouvrir depuis les récents reprend cet état sans relire la solution. Si l’état a été perdu, l’analyse est
  relancée avec les mêmes options.
- **Analyser de nouveau** une source déjà ouverte demande s’il faut remplacer son diagramme.
- **Enregistrer** une analyse en fait un fichier JSON ordinaire ; l’analyse reste dans les récents.

## Formes et textes

- **Ajouter** : le menu « Formes » de la boîte à outils (replié au départ ; un clic sur son titre le replie ou le
  déplie, et cet état est commun à tous les onglets) présente toutes les formes de la même manière, par
  bibliothèque, toutes repliées au départ (un clic sur un nom la déplie) :
  - « Formes de base » : rectangle, ellipse, losange, texte, note, triangle, hexagone, octogone,
    parallélogramme, cylindre, document, nuage ;
  - Infrastructure, Clients, Sécurité et suivi, Structure de code, Décisions et pipelines ;
  - la zone de recherche filtre les modèles par leur nom et leurs mots-clés (casse et accents ignorés, par exemple
    « donnees », « decision » ou « stop ») et déplie les bibliothèques qui ont des modèles trouvés ; le début du nom
    d’une bibliothèque (« infra ») la montre en entier si aucun de ses modèles ne correspond directement ;
  - un clic ajoute la forme au centre de la vue ; un glisser-déposer la pose sur le canevas ;
  - la forme créée porte le nom de sa tuile pour titre (« Losange », « Base de données »…).
- **Structure de code** : chaque élément C# (espace de noms, classe, classe abstraite, interface, struct, record,
  énumération, délégué, attribut, exception, constructeur, méthode, propriété, champ, événement) crée une **note**
  à la manière d’une classe UML : le logo du genre à gauche du titre, des membres d’exemple dans la zone de texte, le
  contour (logo compris) à la couleur du genre. On remplace le titre par le nom du type et le texte par ses membres.
- **Décisions et pipelines** : les formes d’un logigramme, prêtes à l’emploi (Début / Fin, Étape, Décision,
  Entrée / Sortie, Arrêt), puis les étapes d’un pipeline en icônes (Sous-processus, Déclencheur, Compilation, Tests,
  Porte de qualité, Approbation, Rejet, Artefact, Déploiement, Attente, Parallèle, Fusion, Boucle, Notification).
- **Icônes** : les formes d’Infrastructure, Clients, Sécurité et suivi, et les étapes de pipeline, sont des
  **icônes** : le logo vectoriel est la forme elle-même, sans cadre, et son titre est écrit dessous :
  - le titre se modifie comme celui de toute forme (double-clic, ou panneau des propriétés) ;
  - le panneau des propriétés règle la **couleur du logo** ; une icône sélectionnée est entourée d’un cadre pointillé ;
  - une icône peut devenir un rectangle, une ellipse… puis redevenir une icône : son logo est conservé.
- **Renommer** :
  - double-cliquez sur la forme et tapez le nouveau titre ;
  - **Entrée** valide, **Échap** annule ;
  - le titre est aussi modifiable dans le panneau des propriétés.
- **Apparence** (formes autres que texte) :
  - remplissage uni, hachuré ou aquarelle ;
  - couleurs du fond, du texte et du contour ;
  - style et épaisseur du contour ;
  - image personnalisée.
- **Texte** :
  - le texte revient à la ligne dans sa largeur et sa hauteur s’adapte ;
  - alignement à gauche, centré ou à droite.
- **Note** : un titre, puis une zone de texte sur plusieurs lignes.
  - Double-cliquez sur le titre pour le modifier (**Entrée** valide), ou sous le titre pour modifier le texte :
    **Entrée** passe à la ligne, **Ctrl+Entrée** valide, **Échap** annule.
  - Le panneau des propriétés propose aussi le champ **Texte** et la case **Séparer le titre du texte**, cochée par
    défaut : un trait de la couleur du contour sépare alors le titre du texte. Le clic droit propose le même réglage.
  - La largeur est fixe (220 px) ; la hauteur suit le titre et le texte.
  - Une note a l’apparence d’un rectangle (fond, contour, image) et l’alignement d’un texte.
  - Changer la forme d’une note garde son texte, qui réapparaît si elle redevient une note.

## Sélection et organisation

- **Main / pointeur** : avec la main, on fait glisser la feuille. Avec le pointeur, on sélectionne et on déplace les formes.
- **Sélectionner plusieurs formes** :
  - faites glisser dans une zone vide pour les encadrer ;
  - **Ctrl+clic** ajoute une forme à la sélection ou l’en retire.
- **Grouper / Dégrouper** (boîte à outils) : les formes d’un groupe se sélectionnent, se déplacent et se modifient ensemble.
- **Plans** : le clic droit ou le panneau des propriétés passe un élément au premier plan ou à l’arrière-plan.
- **Tout sélectionner** : **Ctrl+A** (ou **Édition › Tout sélectionner**) sélectionne toutes les formes du
  diagramme ; il suffit ensuite de les déplacer, de les modifier ou de les supprimer ensemble. Dans une zone de
  texte, Ctrl+A sélectionne le texte.
- **Supprimer** : la touche **Suppr** efface la sélection.

## Liens

1. Dans la boîte à outils, choisissez :
   - le **sens** : trait, flèche ou double flèche ;
   - le **tracé** : droit, Manhattan (à angles droits) ou spline (courbe).
2. Cliquez sur **Relier**, puis sur la forme source, puis sur la forme cible ; ou glissez de la source à la cible.
   Au survol, les **points d’attache** de la forme apparaissent : le milieu de chaque côté, puis un point tous les
   32 px. Près d’un point (12 px), la souris s’y aimante et l’extrémité du lien y est fixée ; ailleurs dans la
   forme, l’extrémité reste automatique (elle vise le centre et s’écarte des autres liens).
3. Sélectionnez le lien. Le panneau des propriétés permet alors de régler le libellé, les extrémités, la couleur et le style du trait.

Ajustements possibles :

- **Libellé** : faites-le glisser pour le déplacer autour du lien.
- **Spline** : déplacez le point du lien sélectionné ; la courbe passe toujours par lui.
- **Manhattan** : chaque segment du lien sélectionné a une poignée qui le déplace. Un segment relié à une forme
  reste en face d’elle. Un lien part du centre de la source et arrive au centre de la cible (écarté s’il partage ce point avec d’autres
  liens), avec deux angles ; si
  le segment du milieu ferait moins de 12 px, le lien devient droit.
- **Chemin d’un lien Manhattan** : un lien sort toujours tout droit de sa forme sur 24 px au moins ; une poignée
  s’arrête à cette distance. S’il croise
  d’autres liens ou passe sous une forme, il prend un autre chemin (en L, en U, ou par un couloir), en préférant le
  moins d’angles ; pendant un déplacement, il garde son chemin et en change, si besoin, au relâchement.
- **Points d’un lien** : un lien a au plus quatre points (angles ou points de courbe), créés automatiquement quand il
  relie deux formes. On peut les déplacer, mais pas en ajouter ni en retirer. Quand on déplace la source ou la
  cible d’un lien Manhattan, son segment du milieu reste en place et l’angle voisin suit la forme : le lien vise
  toujours le même point d’elle. Quand le segment du milieu devient trop court (moins de 12 px), le lien devient droit. Il ne change
  de sens (départ par le bas ou par le côté) que lorsque les formes passent côte à côte. Déplacer les deux formes
  ensemble déplace tout le lien. Le bouton **Réinitialiser le tracé** reprend le tracé automatique (points d’attache
  compris).
- **Extrémités du lien sélectionné** : un carré à chaque bout. Glissez-le vers un point d’attache de la même forme ou
  d’une autre forme (le lien change alors de source ou de cible), ou au milieu d’une forme pour une extrémité
  automatique. Relâché sur le fond, il ne change rien. Un lien fixé part et arrive exactement à ses points, quel que
  soit son tracé ; en Manhattan, il sort par leur côté, et le segment relié à un point fixé n’a pas de poignée.
  L’optimiseur physique garde les points d’attache, sauf ceux qui font passer un lien sous une forme ou ajoutent un
  croisement ; l’arbre de dépendances les efface, comme les points de passage, et trace chaque lien
  automatiquement quand cela ne croise pas davantage.
- **Extrémités** : un lien vise le centre de ses formes et s’arrête sur leur contour réel (bord de l’ellipse, du
  losange, coin arrondi…), à 3 px du trait. Il s’arrête un peu avant un texte, et sous une icône, au cadre du logo
  et de son titre. Le milieu de chaque côté attire les liens : un lien y arrive exactement, ou à 32 px au moins.
  Plusieurs liens qui arriveraient au même endroit sont donc soit nettement séparés, soit exactement confondus (si
  le côté est trop court) ; un lien Manhattan dont on a réglé les angles garde sa place, et les autres s’en
  écartent. Une poignée qui déplace le segment relié à une forme est attirée de même par le milieu du côté. Les segments du milieu de liens Manhattan qui partagent une forme sont eux aussi séparés, dans l’ordre
  qui évite de les croiser.
- **Une cible par lien** : un lien relie toujours une source à une seule cible.
  - Les liens multi-cibles (un tronc qui se divise en branches) ont été retirés.
  - Un ancien fichier qui en contient est converti à l’ouverture : chaque ancien lien multi-cibles devient un lien
    simple par cible, avec le même style et le même libellé.

## Onglets

| Action | Comment |
|---|---|
| Nouvel onglet sur la page d’accueil | **Ctrl+N** ou **Fichier › Nouveau** |
| Ouvrir un fichier | **Fichier › Ouvrir…** |
| Changer d’onglet | clic, **Ctrl+Tab**, **Ctrl+Maj+Tab** |
| Fermer un onglet | **×** de l’onglet, clic molette, **Ctrl+F4**, **Fichier › Fermer** |
| Placer la barre d’onglets | **Affichage › Disposition des onglets**, clic droit sur un onglet, ou **Paramètres** |

Comportements à connaître :

- **Fichier déjà ouvert** : ouvrir un fichier déjà ouvert active simplement son onglet.
- **Onglet vierge** : ouvrir un fichier depuis un onglet « vierge » (nouveau, jamais modifié) remplace cet onglet.
- **Modifications non enregistrées** : un astérisque (`Titre*`) les signale. Fermer un tel onglet demande confirmation.
- **Toujours un onglet** : il reste au moins un onglet ouvert. Fermer le dernier rouvre la page d’accueil.
- **Placement de la barre** : en haut de la vue, ou sur une barre verticale à gauche ou à droite, comme dans Visual Studio.
- **Au redémarrage** : les onglets ouverts à la fermeture sont rouverts dans le même ordre, l’onglet actif en
  avant. Un diagramme est relu depuis son fichier ; une analyse reprend dans son état à la fermeture, sans être
  relancée.

## Nature du diagramme

Quand rien n’est sélectionné, le panneau des propriétés montre la **nature du diagramme** :

- **Dessin** : formes et liens libres, boucles comprises ;
- **Dépendances** : chaque lien va d’un projet vers un projet dont il dépend. Aucune dépendance circulaire n’est
  admise. Un lien qui en fermerait une est refusé, que ce soit à sa création ou en changeant son sens ou ses
  extrémités. La barre d’état cite alors la boucle, par exemple « Lien refusé : il créerait une dépendance
  circulaire (A → B → C → A) ».

Une analyse de solution produit un diagramme de dépendances. Passer un dessin en dépendances est refusé s’il
contient une boucle. Un fichier de dépendances qui contient une boucle est refusé à l’ouverture.

## Optimiser le diagramme

Le bouton **Optimiser le diagramme** propose deux moteurs dans un menu. Celui qui convient à la nature du diagramme
est marqué « (conseillé) » :

- **Disposition physique**, conseillée pour un dessin (ci-dessous) ;
- **Arbre de dépendances**, conseillé pour un diagramme de dépendances (voir plus bas).

L’optimisation après une analyse utilise le moteur conseillé.

### Disposition physique

Elle réorganise les formes automatiquement. Elle cherche, dans cet ordre de priorité :

1. **Aucune forme qui en chevauche une autre**, et aucun libellé de lien posé sur une forme (ou caché par elle).
2. **Aucun lien qui passe sous une forme.**
3. **Le moins possible de croisements entre liens.**
4. **Des groupes rassemblés et distincts** : les membres d’un groupe sont plus proches entre eux que des autres formes.
5. **Une disposition proche de la vôtre** : l’optimiseur ne produit pas une grille uniforme. Il respecte l’organisation générale que vous aviez imaginée.

Il fonctionne comme un petit système physique :

- les liens rapprochent les formes reliées ;
- les formes trop proches se repoussent ;
- les formes reliées par des liens qui se croisent sont échangées quand cela améliore le résultat ;
- il essaie aussi de **grands changements** : déplacer une forme mal placée à l’autre bout du diagramme, retourner
  ou tourner tout un groupe, ou repartir d’une disposition calculée à partir des seuls liens. Ces changements ne
  sont gardés que s’ils apportent nettement plus qu’ils n’éloignent de votre disposition.

Les **textes** sont traités à part :

- **Texte relié à une forme** (un titre, une annotation) : il reste collé à cette forme exactement comme avant.
- **Texte isolé** : il est libre de se déplacer.

À la fin, la barre d’état donne un bilan, par exemple :

> Diagramme optimisé (croisements de liens : 4 → 6 ; liens passant sous une forme : 35 → 0) — Ctrl+Z permet d’annuler

Dans cet exemple, l’optimiseur a accepté deux croisements de plus pour dégager 35 liens qui passaient sous des
formes : cette règle passe avant les croisements.

Ce qu’il faut savoir :

- **Rien de mieux** : si aucune meilleure disposition n’est trouvée, le diagramme n’est pas modifié et le message le dit.
- **Défauts restants** : si des chevauchements ou des liens sous une forme subsistent, le bilan le précise.
- **Annulation en cours de calcul** : le bouton **Annuler** de l’animation arrête le calcul sans rien modifier.
  Fermer l’onglet arrête aussi le calcul.
- **Un seul Ctrl+Z** : l’optimisation compte pour une seule action ; **Ctrl+Z** l’annule entièrement.
- **Tracés manuels** : les points réglés des liens sont effacés ; chaque lien revient à son tracé automatique.
- **En arrière-plan** : le calcul dure environ une seconde pour une trentaine de formes, et l’application reste
  utilisable pendant ce temps.
  - Le diagramme concerné est **grisé et verrouillé** : ni modification, ni annulation, ni suppression.
  - Une animation nommée « Optimisation du diagramme… » s’affiche au centre, avec un bouton **Annuler**.
  - Une barre de progression montre l’avancement du calcul, et une ligne l’évolution des défauts depuis le départ,
    par exemple « Croisements de liens : 11 → 7 ; liens sous une forme : 9 → 0 ».
  - L’onglet affiche le symbole ⟳.
  - Avec la disposition physique, les courbes de coût de chaque départ, puis de chaque affinage, se dessinent en
    direct sous la barre (mêmes courbes que la relecture ci-dessous, une couleur par piste). Les échelles s’ajustent
    au fil du calcul.

### Visualiser l’optimisation

Après une optimisation, même sans meilleure disposition trouvée, le bouton **▶ Visualiser l’optimisation** rejoue
les étapes suivies par le moteur, par-dessus le diagramme. Le diagramme n’est pas modifié ; **Fermer** y revient.
Une nouvelle optimisation ou la fermeture de l’onglet oublie l’enregistrement précédent.

- **Animation** : les formes glissent d’une image à la suivante. La barre de lecture permet la lecture ou la pause,
  l’image précédente ou suivante, la première ou la dernière, une vitesse de ×0,5 à ×4, et le curseur se déplace à
  la main. Au-dessus, l’étape en cours (« Départ 3 : actuelle, espacement × 1,5 · Recuit ») et sa note.
- **Vue** : **Recadrer automatiquement** (coché à l’ouverture) garde tout le diagramme visible à chaque image, même
  quand il s’étale. Glisser déplace la vue, Ctrl + molette zoome, comme les boutons de zoom ; toucher la vue décoche
  le recadrage, la case le rétablit. Le diagramme rejoué ne se modifie pas.
- **Graphique** : il se construit au fil de la lecture.
  - En haut, les **fautes graves** (chevauchements, liens sous une forme), en marches.
  - En bas, le **coût** réduit entre 0 (le plus bas de toute l’optimisation) et 1 (le plus haut).
  - Le meilleur est celui qui a le moins de fautes graves ; à égalité, le coût le plus bas.
  - Les traits verticaux marquent les phases : départs, affinage, finition. Un trait plein signale un changement de
    mesure (le moteur physique choisit son départ avec un tracé simplifié, puis affine avec le tracé dessiné).
- **Comparer les départs** : à droite, une piste par départ. Cocher une piste affiche ses courbes ; cliquer son nom
  l’anime. Le départ retenu porte une ★, sur la liste et au bout de sa courbe.
- **Fin de la lecture** : un message nomme la disposition retenue, ou explique pourquoi la piste animée ne l’a pas
  été (« Non retenu : 0 faute grave, 0 croisement, coût 1212, contre … pour Départ 3 … »).

### Arbre de dépendances

Il range les projets par **étages** :

- en bas, les projets qui ne dépendent de rien ;
- chaque projet juste au-dessus de la plus haute de ses dépendances ;
- en haut, les projets dont personne ne dépend.

Deux projets qui dépendent l’un de l’autre, même indirectement, ne sont jamais au même étage. Dans chaque étage,
l’ordre des projets réduit au mieux les croisements. Les formes ne se chevauchent pas.

Chaque lien part du bas de son projet et arrive en haut de sa dépendance, à angles droits, en passant entre les
étages. Aucun lien ne passe sur ou sous une forme. Un lien ne se décale qu’une fois : il descend tout droit sous son
projet, change de colonne entre deux étages, puis descend tout droit jusqu’à sa dépendance (deux angles au plus).
Ces angles sont des points du lien, comme ailleurs :

- déplacer les deux formes d’un lien les déplace ;
- déplacer une seule des deux laisse les angles en place ; l’angle voisin ne glisse que pour rester en face d’elle ;
- changer le tracé du lien les efface aussi.

Un diagramme qui contient une dépendance circulaire est refusé par ce moteur, avec la boucle citée.
  - Les menus, les autres onglets et les nouveaux diagrammes restent utilisables.
- **Déterministe** : le même diagramme donne toujours le même résultat.

## Vue et navigation

- **Ctrl + molette** : zoomer autour du pointeur.
- **Maj + molette** : défiler horizontalement.
- **Boutons en bas à droite du canevas** : zoomer, dézoomer, recentrer sur les formes, revenir à 100 %.
- **Thème** : **Affichage › Mode sombre** bascule entre le thème clair et le thème sombre.

## Fichiers

| Commande | Effet |
|---|---|
| **Enregistrer** (**Ctrl+S**) | Enregistre dans le fichier d’origine. Pour un nouveau diagramme, demande un emplacement. Indisponible sur la page d’accueil, comme les exports. |
| **Exporter en JSON…** | Écrit une copie JSON (même format que l’enregistrement). |
| **Exporter en DOT…** | Format Graphviz (`dot -Tsvg fichier.dot`). Une icône devient un texte. |
| **Exporter en GraphML…** | Format XML lu par yEd, Gephi ou NetworkX. Toutes les propriétés y sont, images comprises : réimporté, le diagramme est identique. |
| **Exporter en CSV…** | Tableau pour un tableur : une ligne par élément, colonne `type` (`diagramme`, `forme`, `lien`), séparateur « ; ». Toutes les propriétés, sauf les images. |
| **Importer › Depuis JSON / DOT / GraphML / CSV…** | Ouvre le fichier dans un nouvel onglet (voir ci-dessous). |
| **Exporter en PNG…** | Image du diagramme entier, éléments hors écran compris. |

- **Importer** :
  - le diagramme importé s’ouvre dans un nouvel onglet, nommé d’après le fichier, **non enregistré** : Ctrl+S demande
    un emplacement, et la fermeture demande confirmation ;
  - les formes sans position sont posées en grille, puis l’optimiseur conseillé les range (Ctrl+Z annule ce
    rangement) ;
  - **DOT** : nœuds, liens (`a -> b -> c`), `label`, `shape`, couleurs (ramenées à la palette), `style`, `pos`, `dir` ;
    un sous-graphe `cluster` devient un groupe ;
  - **CSV** : séparateur « ; » ou « , ». Un tableau minimal suffit, par exemple les colonnes `Titre`, `Source`,
    `Cible`, `Libellé` : une ligne avec une source et une cible est un lien, désignant ses formes par leur titre
    (créées au besoin) ;
  - **GraphML** : les fichiers d’autres logiciels donnent leurs nœuds et leurs arêtes, avec leur titre (`label`) ;
  - un fichier illisible, ou un diagramme invalide (par exemple un cycle dans un diagramme de dépendances), est
    refusé avec un message qui situe l’erreur.
- **Fichiers invalides** : un fichier endommagé, ou écrit par une version plus récente, est refusé avec un message clair, et rien n’est modifié.
- **Enregistrement sûr** : les enregistrements sont atomiques. Une coupure pendant l’écriture ne corrompt pas le fichier existant.
- **Fermeture de l’application** : si des diagrammes ont des modifications non enregistrées, une question les
  liste.
  - **Oui** enregistre chacun d’eux. Pour un diagramme jamais enregistré, un emplacement est demandé.
  - **Non** quitte sans enregistrer.
  - **Annuler** garde l’application ouverte. Renoncer au choix d’un emplacement, ou un échec d’écriture, garde
    aussi l’application ouverte.

  Un calcul en cours est arrêté. La liste des onglets ouverts est mémorisée pour le prochain démarrage.

## Paramètres

Le menu **Paramètres** permet de choisir :

- le thème par défaut (clair ou sombre) ;
- la police de l’application et celle des diagrammes ;
- l’affichage de la grille ;
- la position des onglets.

Ces choix sont enregistrés dans `%AppData%\ArchiViewer\settings.json`, avec les fichiers récents et les options
d’analyse. L’état des analyses récentes est conservé dans `%AppData%\ArchiViewer\Analyses\`.

## Raccourcis

| Raccourci | Action |
|---|---|
| Ctrl+N | Nouvel onglet (page d’accueil) |
| Ctrl+S | Enregistrer le diagramme actif |
| Ctrl+F4 | Fermer l’onglet actif |
| Ctrl+Tab / Ctrl+Maj+Tab | Onglet suivant / précédent |
| Ctrl+Z | Annuler |
| Ctrl+Y ou Ctrl+Maj+Z | Rétablir |
| Ctrl+A | Tout sélectionner |
| Suppr | Supprimer la sélection |
| Ctrl+clic | Ajouter ou retirer de la sélection |
| Ctrl+molette | Zoom |
| Maj+molette | Défilement horizontal |
| Double-clic sur une forme | Modifier son titre (Entrée valide, Échap annule) |
| Clic molette sur un onglet | Fermer l’onglet |
