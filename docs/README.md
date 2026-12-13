# Documentation d’ArchiViewer

ArchiViewer est une application de bureau Windows (WPF, .NET 10) pour dessiner des diagrammes d’architecture :
formes, textes, liens, groupes. Elle permet aussi d’optimiser automatiquement la disposition, puis d’enregistrer
le diagramme en JSON ou de l’exporter (JSON, DOT, GraphML, CSV, PNG). Elle sait aussi analyser une solution .NET
pour en dessiner les dépendances.

Cette documentation s’adresse à trois lecteurs. Chacun peut lire sa partie sans les autres.

| Lecteur | Point d’entrée | Contenu |
|---|---|---|
| **Utilisateur** | [Guide d’utilisation](utilisateur/guide.md) | Ce que fait l’application, comment s’en servir, raccourcis, optimisation |
| **Développeur** | [Prise en main](technique/prise-en-main.md) | **Commencer ici** : installer, ordre de lecture, où trouver quoi, premières modifications, pièges |
| | [Glossaire](technique/glossaire.md) | Le vocabulaire du projet, avec le type ou le fichier de chaque terme |
| | [Architecture technique](technique/architecture.md) | Projets, dépendances, organisation du code, injection, MVVM, exécution et performances, conventions |
| | [Flux principaux](technique/flux.md) | Modifier, optimiser, ouvrir et enregistrer, analyser : le parcours de bout en bout |
| | [Édition et historique](technique/edition-historique.md) | `DiagramEditor`, annuler/rétablir, sélection, onglets |
| | [Géométrie et rendu](technique/geometrie-rendu.md) | Formes, tracé d’un lien, arrangement de tous les liens (écartement, dénouage, pistes, chemins), cache, rendu WPF |
| | [Fichiers et paramètres](technique/fichiers-parametres.md) | Format JSON, validation, exports, paramètres utilisateur |
| | [Analyse des solutions .NET](technique/analyse-solutions.md) | Lecture des solutions et projets, diagramme de dépendances |
| | [Moteur de mise en page physique](technique/mise-en-page-physique.md) | Algorithme d’« Optimiser le diagramme » (dessins), réglages, limites |
| | [Moteur « Arbre de dépendances »](technique/mise-en-page-arbre.md) | Étages, croisements, tracé des liens entre étages (diagrammes de dépendances) |
| | [Tests et compilation](technique/tests-build.md) | Lancer, tester, faux services, vérifier qu’une optimisation ne change aucun résultat |
| **Architecte** | [Vision et décisions](architecture/vision.md) | Principes, décisions structurantes, dette, évolutions possibles |

## En une minute

```powershell
dotnet build .\ArchiViewer.slnx                       # compile toute la solution
dotnet test  .\ArchiViewer.slnx                       # lance les tests xUnit (≈ 696, une quinzaine de secondes)
dotnet run --project .\src\GUI\ArchiViewer.App       # démarre l’application
```

Le fichier [`Demo-Plateforme-Reservation.json`](../Demo-Plateforme-Reservation.json), à la racine du dépôt, est un
diagramme d’exemple. On peut l’ouvrir avec **Fichier › Ouvrir…**.
