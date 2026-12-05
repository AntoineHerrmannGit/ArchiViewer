# ArchiViewer

ArchiViewer est une application de bureau Windows permettant de créer et modifier des diagrammes sur un canevas : formes, textes, liens, mise en page, puis enregistrement ou export.

![ArchiViewer affichant un parcours simple de réservation](docs/images/archiviewer-diagramme.png)

*Exemple réalisé dans l’application : un client choisit un séjour, puis confirme sa réservation.*

## Prérequis

- Windows (l’application utilise WPF).
- Le SDK .NET 10 pour compiler et lancer le projet.

## Lancer l’application

Depuis le dossier racine de la solution :

```powershell
dotnet run --project .\ArchiViewer.csproj
```

Pour compiler toute la solution :

```powershell
dotnet build .\AchiViewer.slnx --configuration Release
```

## Créer un diagramme

1. Dans **Fichier > Nouveau**, créez une feuille.
2. Dans la boîte à outils à gauche, ajoutez un rectangle, une ellipse, un losange ou un élément texte. Sélectionnez une forme pour la déplacer ; double-cliquez sur son titre pour le modifier, ou utilisez le panneau de propriétés à droite.
3. Pour ajouter un lien, choisissez son sens et son tracé dans la boîte à outils, cliquez sur **Relier deux formes**, puis sur la forme source et la forme cible. Sélectionnez ensuite le lien pour régler son libellé et ses propriétés.
4. Au besoin, utilisez **Optimiser le diagramme** pour réorganiser les formes, ou les commandes de zoom et de recentrage au bas du canevas.
5. Utilisez **Fichier > Enregistrer** pour sauvegarder le diagramme au format JSON. La première sauvegarde vous demande un emplacement.

Pour essayer un exemple fourni avec le projet, ouvrez **Fichier > Ouvrir…** et sélectionnez [`Demo-Plateforme-Reservation.json`](Demo-Plateforme-Reservation.json).

## Enregistrer et exporter

- Les diagrammes sont enregistrés au format JSON et peuvent être rouverts dans ArchiViewer.
- **Fichier > Exporter en JSON…** crée une copie JSON.
- **Fichier > Exporter en DOT…** exporte au format DOT, utilisable avec Graphviz.
- **Fichier > Exporter en PNG…** produit une image du diagramme entier.

## Raccourcis et navigation

- `Ctrl+Z` : annuler.
- `Ctrl+Y` ou `Ctrl+Maj+Z` : rétablir.
- `Suppr` : supprimer la sélection.
- `Ctrl` + molette : zoomer autour du pointeur.
- `Maj` + molette : faire défiler horizontalement.
- Le bouton avec la main bascule entre le déplacement du canevas et le mode sélection.

Le menu **Astuces** de l’application décrit également les interactions et options disponibles.
