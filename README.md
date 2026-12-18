# ArchiViewer

ArchiViewer est une application de bureau Windows pour créer et modifier des diagrammes d’architecture sur un
canevas. Elle permet de :

- placer des formes, des textes et des notes (un titre et une zone de texte), puis les relier par des liens ;
- regrouper des formes ;
- optimiser automatiquement la disposition ;
- enregistrer en JSON ; exporter en DOT, GraphML, CSV ou PNG ; importer depuis JSON, DOT, GraphML ou CSV.

Plusieurs diagrammes peuvent être ouverts à la fois, chacun dans son onglet.

![ArchiViewer affichant un parcours simple de réservation](docs/images/archiviewer-diagramme.png)

*Exemple réalisé dans l’application : un client choisit un séjour, puis confirme sa réservation.*

## Prérequis

- Windows (l’application utilise WPF).
- Le SDK .NET 10 pour compiler et lancer le projet.

## Lancer l’application

Depuis le dossier racine du dépôt :

```powershell
dotnet run --project .\src\GUI\ArchiViewer.App
```

Pour compiler toute la solution, puis lancer les tests :

```powershell
dotnet build .\ArchiViewer.slnx --configuration Release
dotnet test  .\ArchiViewer.slnx
```

## Créer un diagramme

1. **Nouveau diagramme** : **Fichier › Nouveau** (`Ctrl+N`) ouvre un diagramme vierge dans un nouvel onglet.
2. **Formes** :
   - dépliez le menu **Formes** de la boîte à outils, à gauche (replié au départ, comme ses bibliothèques), puis
     ajoutez une forme de base (rectangle, ellipse, losange, texte, note, triangle, hexagone, octogone,
     parallélogramme, cylindre, document, nuage) ou une forme d’une autre bibliothèque (serveur, base de données,
     file de messages…), par un clic ou un glisser-déposer ; la recherche déplie les bibliothèques trouvées ;
   - sélectionnez une forme pour la déplacer ;
   - double-cliquez sur son titre pour le modifier (sur le texte d’une note pour modifier ce texte), ou utilisez le
     panneau des propriétés, à droite.
3. **Liens** :
   - choisissez le sens et le tracé (droit, Manhattan ou spline) ;
   - cliquez sur **Relier deux formes**, puis sur la forme source et la forme cible ;
   - sélectionnez le lien pour régler son libellé et ses propriétés.
4. **Groupes** : sélectionnez plusieurs formes (encadrement ou `Ctrl+clic`), puis **Grouper**.
5. **Enregistrement** : **Fichier › Enregistrer** (`Ctrl+S`) sauvegarde au format JSON. La première sauvegarde
   demande un emplacement.

Un exemple est fourni avec le projet : ouvrez [`Demo-Plateforme-Reservation.json`](Demo-Plateforme-Reservation.json)
avec **Fichier › Ouvrir…**.

## Onglets

- **Un onglet par diagramme**, avec son propre historique d’annulation et son propre zoom.
- **Navigation** : `Ctrl+Tab` et `Ctrl+Maj+Tab` passent d’un onglet à l’autre.
- **Fermeture** : `Ctrl+F4`, le bouton **×** ou un clic molette ferme l’onglet. Une confirmation est demandée s’il
  a des modifications non enregistrées.
- **Placement** : la barre d’onglets se place en haut, ou sur une barre verticale à gauche ou à droite
  (**Affichage › Disposition des onglets**, ou **Paramètres**).
- **Au redémarrage** : les onglets ouverts sont rouverts.
- **Quitter l’application** : si des diagrammes ont des modifications non enregistrées, ArchiViewer propose de
  les enregistrer (**Oui**), de quitter sans enregistrer (**Non**) ou de rester dans l’application (**Annuler**).

## Optimiser le diagramme

**Optimiser le diagramme** propose deux moteurs ; celui qui convient à la nature du diagramme (dessin ou
dépendances) est marqué « conseillé ».

L’**arbre de dépendances**, conseillé pour l’analyse d’une solution, range les projets par étages :
- ceux sans dépendance en bas ;
- chaque projet juste au-dessus de sa dépendance la plus haute.

Il réduit les croisements et trace les liens entre les étages, sans chevauchement ni lien sous une forme. Il refuse
un diagramme qui contient une dépendance circulaire.

La **disposition physique** réorganise les formes comme un système physique :

- les liens rapprochent les formes reliées ;
- les formes trop proches se repoussent ;
- des formes sont échangées pour défaire des croisements de liens ;
- de grands changements sont aussi essayés : une forme mal placée déplacée loin, un groupe retourné ou tourné,
  une disposition recalculée à partir des seuls liens.

Le résultat respecte, par ordre de priorité :

1. aucun lien ne doit courir sur un autre ; aucune forme ne doit en chevaucher une autre, ni recouvrir le libellé
   d’un lien ;
2. aucun lien ne doit passer sous une forme ;
3. le moins possible de croisements de liens ;
4. des groupes rassemblés et bien distincts ;
5. une disposition proche de la vôtre.

Enfin, deux passes de finition, sans ajouter de croisement ni d’autre défaut :

- les liens qui frôlent une forme (à moins de 12 px) en sont écartés ;
- chaque forme restée loin de ses voisines est tirée par ses liens, comme une balle molle qui écarte les formes sur son
  passage, des formes les moins reliées aux plus reliées : les liens raccourcissent.

Un texte relié à une forme, comme un titre, reste collé à elle.

Le calcul se fait **en arrière-plan**, et l’application reste utilisable :

- le diagramme concerné est grisé et verrouillé ;
- une animation « Optimisation du diagramme… » s’affiche, avec un bouton **Annuler** ;
- avec la disposition physique, les courbes de coût de chaque départ se dessinent en direct sous l’animation ;
- vous pouvez continuer à travailler dans les autres onglets.

À la fin, la barre d’état donne le bilan (croisements, chevauchements et liens dégagés). `Ctrl+Z` annule toute
l’optimisation d’un coup. Si aucune meilleure disposition n’est trouvée, le diagramme n’est pas modifié.

**Visualiser l’optimisation** rejoue ensuite les étapes du calcul, sans toucher au diagramme :

- une animation des formes, avec lecture, pause, image par image et vitesse de ×0,5 à ×4 ;
- la vue se recadre à chaque image pour garder tout le diagramme visible, ou reste libre (glisser, `Ctrl` +
  molette) ;
- un graphique à deux courbes par piste : les fautes graves (chevauchements, liens sous une forme) en haut, le coût
  ramené entre 0 et 1 en bas ;
- une piste par départ, à cocher pour les comparer ; le départ retenu porte une ★, et un message de fin dit pourquoi
  une piste a été retenue ou non.

## Enregistrer et exporter

- **Enregistrement** : les diagrammes sont enregistrés au format JSON et peuvent être rouverts dans ArchiViewer.
  L’écriture est atomique : une coupure ne corrompt pas un fichier existant.
- **Fichier › Exporter en JSON…** crée une copie JSON.
- **Fichier › Exporter en DOT…** exporte au format DOT, utilisable avec Graphviz.
- **Fichier › Exporter en GraphML…** écrit un XML lu par yEd, Gephi ou NetworkX, sans perte.
- **Fichier › Exporter en CSV…** écrit un tableau (une ligne par élément, séparateur « ; »).
- **Fichier › Exporter en PNG…** produit une image du diagramme entier.
- **Fichier › Importer** ouvre un fichier JSON, DOT, GraphML ou CSV dans un nouvel onglet non enregistré ; les formes
  sans position sont posées en grille, puis rangées par l’optimiseur.

## Raccourcis

| Raccourci | Action |
|---|---|
| `Ctrl+N` | Nouveau diagramme (nouvel onglet) |
| `Ctrl+S` | Enregistrer le diagramme actif |
| `Ctrl+F4` | Fermer l’onglet actif |
| `Ctrl+Tab` / `Ctrl+Maj+Tab` | Onglet suivant / précédent |
| `Ctrl+Z` | Annuler |
| `Ctrl+Y` ou `Ctrl+Maj+Z` | Rétablir |
| `Ctrl+A` | Tout sélectionner |
| `Suppr` | Supprimer la sélection |
| `Ctrl` + molette | Zoomer autour du pointeur |
| `Maj` + molette | Défiler horizontalement |

Le bouton avec la main bascule entre le déplacement du canevas et le mode sélection. Le menu **Astuces** de
l’application décrit les autres interactions.

## Documentation

La documentation complète est dans [`docs/`](docs/README.md) :

- le [guide d’utilisation](docs/utilisateur/guide.md) ;
- pour un développeur qui découvre le code : la [prise en main](docs/technique/prise-en-main.md) et le
  [glossaire](docs/technique/glossaire.md) ;
- la documentation technique pour les développeurs : [architecture](docs/technique/architecture.md),
  [flux principaux](docs/technique/flux.md),
  [moteur de mise en page](docs/technique/mise-en-page-physique.md)… ;
- la [vision d’architecture](docs/architecture/vision.md).
