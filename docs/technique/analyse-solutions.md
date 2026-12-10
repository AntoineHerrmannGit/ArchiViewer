# Analyse des solutions .NET

Le module `ArchiViewer.Analysis.DotNet` lit une solution .NET (`.sln` ou `.slnx`) et ses projets (`.csproj`,
`.vbproj`, `.fsproj`), puis construit le **diagramme de dépendances** de la solution. Le résultat est un
`DiagramDocument` ordinaire : il se modifie, s’optimise, s’enregistre et s’exporte comme un diagramme dessiné à la
main.

Le module dépend de `ArchiViewer.Domain` et du contrat commun `ArchiViewer.Analysis`.

## Contrat commun des langages (`ArchiViewer.Analysis`)

Chaque langage est un `ICodeAnalyzer`, enregistré par `services.AddCodeAnalyzer<T>()` (`TryAddEnumerable`). Le
catalogue `ICodeAnalyzerCatalog` les liste. L’interface n’a aucune connaissance d’un langage particulier.

| Membre | Rôle |
|---|---|
| `Id`, `Name` | identifiant stable (mémorisé dans les paramètres) et nom affiché (« .NET ») |
| `SourceKind`, `FilePatterns`, `SourceDescription` | fichier (extensions ou noms exacts) ou dossier ; filtre du dialogue |
| `Options` | descripteurs `ToggleOption` (case à cocher) et `ChoiceOption` (boutons radio), rendus génériquement |
| `Analyze(source, AnalysisOptionValues, ct)` | **synchrone**, vérifie l’annulation ; renvoie `AnalysisResult` (diagramme, bilan, avertissements) |

Ajouter un langage (C++, Python…) : un projet `ArchiViewer.Analysis.Xxx` avec son `ICodeAnalyzer`, son extension
`AddArchiViewerXxxAnalysis()`, et son appel dans `App.xaml.cs`. Le dialogue affiche alors un choix de langage.

```csharp
services.AddArchiViewerDotNetAnalysis();

var analyzer = provider.GetRequiredService<ICodeAnalyzerCatalog>().Find(DotNetSolutionAnalyzer.AnalyzerId)!;
var result = analyzer.Analyze(@"C:\Depot\MaSolution.slnx", AnalysisOptionValues.Empty, cancellation);
// result.Document : diagramme prêt à ouvrir ; result.Summary : « 15 projets, 3 paquets »
```

Options de l’analyse .NET, toutes proposées dans le dialogue (un test vérifie que chaque propriété de
`DependencyDiagramOptions` a la sienne) :

| Clé | Libellé | Valeurs (défaut en gras) | Réglage du diagramme |
|---|---|---|---|
| `paquets` | Paquets NuGet | `tous`, **`sans-systeme`**, `aucun` | `IncludePackages`, `ExcludedPackagePrefixes` |
| `tests` | Projets de tests | **vrai**, faux | `IncludeTestProjects` |
| `externes` | Projets référencés hors de la solution | **vrai**, faux | `IncludeExternalProjects` |
| `frameworks` | Frameworks cibles sous le nom des projets | **vrai**, faux | `ShowTargetFrameworks` |
| `groupes` | Grouper les projets par dossier de solution | **vrai**, faux | `GroupBySolutionFolder` |
| `rangee` | Formes par rangée, au plus | `4`, `6`, **`8`**, `12` | `MaximumNodesPerRow` |

## Intégration dans l’interface

- **Entrées** : tuile « Analyser du code » de la page d’accueil (`AnalyzeStartAction`, point d’extension
  `IStartAction`) et menu **Fichier › Analyser du code…** (`MainWindowViewModel.AnalyzeCodeCommand`).
- **Dialogue** : `AnalysisDialogViewModel` (vue `AnalysisWindow`). Il reprend le dernier langage, la dernière source
  et les options mémorisées, change de langage si la source saisie appartient à un autre, et valide la source
  (`TryAccept`, messages exacts testés).
- **Exécution** (`MainWindowViewModel.Analysis.cs`) : `RunExclusiveAsync` sur l’onglet cible (onglet vierge actif,
  sinon nouvel onglet), puis optimisation facultative. Le résultat est marqué enregistré (pas d’astérisque),
  l’optimisation reste annulable.
- **Origine** : `DocumentViewModel.Analysis` (`AnalysisOrigin` : langage, source, options, `SnapshotId`). Le titre
  de l’onglet est le nom de la source. Enregistrer le diagramme retire l’origine.
- **Avertissements** : la barre d’état les annonce (`StatusBarViewModel.Show(message, détails, libellé)`) ; le lien
  ouvre leur liste (30 au plus).
- **Reprise** : à la fermeture de l’onglet et à la sortie, l’état est écrit par `IAnalysisSnapshotStore` ; voir
  [Fichiers et paramètres](fichiers-parametres.md).

## Chaîne de traitement

```
SolutionFileReader      .sln (texte) ou .slnx (XML) → projets, dossiers de solution, entrées ignorées
   └─► SolutionAnalyzer       lit chaque projet, puis les projets référencés hors solution, de proche en proche
         └─► ProjectFileReader      XML du projet → SDK, frameworks, références de projets et de paquets
               └─► SolutionModel          modèle neutre, sans notion de diagramme, avec ses avertissements
                     └─► DependencyDiagramBuilder   formes, liens, groupes, disposition en couches
```

| Type | Rôle |
|---|---|
| `Model/` | `SolutionModel`, `ProjectModel`, `PackageReferenceModel` (un fichier chacun) |
| `Reading/SolutionFileReader.cs` | lecture des deux formats de solution |
| `Reading/ProjectFileReader.cs` | lecture d’un projet, propriétés, versions centrales, `packages.config` |
| `Reading/SolutionAnalyzer.cs` | `ISolutionAnalyzer` : la solution entière, sans s’arrêter à un projet en erreur |
| `Diagram/DependencyDiagramBuilder.cs` | `IDependencyDiagramBuilder` : modèle → diagramme |
| `Diagram/DependencyDiagramOptions.cs` | filtres et présentation |
| `DotNetSolutionAnalyzer.cs` | `ICodeAnalyzer` du langage .NET : options, analyse puis construction |

## Lecture des projets : XML direct

Les fichiers sont lus comme du XML, **sans évaluation MSBuild** : l’analyse est rapide, déterministe et ne
demande pas de SDK installé. En contrepartie :

- **Conditions ignorées** : tous les éléments sont retenus, et la dernière définition d’une propriété l’emporte.
- **Propriétés** : `$(Nom)` est remplacé à partir du projet, du `Directory.Build.props` le plus proche et de
  quelques propriétés prédéfinies (`MSBuildProjectDirectory`, `MSBuildProjectName`, `MSBuildThisFileDirectory`,
  `SolutionDir`…). Une valeur non résolue devient un avertissement.
- **Versions de paquets** : `VersionOverride`, sinon `Version` (attribut ou élément), sinon la version centrale du
  `Directory.Packages.props` le plus proche. Les anciens projets sans `PackageReference` lisent leur
  `packages.config`.
- **Ancien format de projet** : `TargetFrameworkVersion` `v4.7.2` devient `net472`.
- **Projet de tests** : propriété `IsTestProject` à `true`, ou paquet `Microsoft.NET.Test.Sdk`.
- **Non pris en charge** : imports autres que `Directory.Build.props`, `GlobalPackageReference`, dépendances
  transitives, `FrameworkReference`.

Un projet absent, illisible ou d’un type non pris en charge devient un **avertissement**, et le projet reste dans
le diagramme, marqué « (introuvable) ». Seul un fichier de solution illisible arrête l’analyse
(`InvalidDataException` ou `IOException`).

## Le diagramme produit

- **Nature** : le diagramme est un diagramme de **dépendances** (`DiagramKind.Dependencies`). L’optimisation après
  l’analyse utilise donc le moteur [« Arbre de dépendances »](mise-en-page-arbre.md).
- **Référence circulaire** : une solution dont des projets se référencent en boucle (invalide pour MSBuild) est
  **refusée**, avec le cycle cité : « la solution contient une dépendance circulaire entre projets (A → B → A) ».
- **Disposition en couches** : un projet est placé au-dessus de tous les projets dont il dépend. Une couche de plus de `MaximumNodesPerRow` formes (8 par défaut) s’étale sur plusieurs
  rangées. L’ordre dans chaque couche est affiné par barycentres (trois balayages) pour limiter les croisements.
  L’optimiseur peut ensuite améliorer la disposition.
- **Paquets NuGet** : aucun paquet n’a sa propre forme. Chacun figure dans la forme du projet qui le déclare,
  avec sa version (`Serilog 4.0.0`, l’identifiant seul si la version est inconnue), par ordre alphabétique. Un
  projet qui affiche des paquets est une **note** : le projet (nom, frameworks) en titre, ses paquets sous le trait
  de séparation. Un projet sans paquet affiché est un rectangle.
- **Liens** : orientés du projet qui dépend vers sa dépendance, bleus et pleins, en **tracé Manhattan**. Les
  segments horizontaux et verticaux contournent mieux les formes qu’une ligne droite, et l’optimiseur évalue ce
  tracé réel (solution ArchiViewer : 0 lien sous une forme après optimisation, contre 2 en ligne droite).
- **Formes** :

  | Nature | Forme | Couleurs | Contour |
  |---|---|---|---|
  | projet de la solution | rectangle | `Blue100` / `Blue500` | plein |
  | projet de tests | rectangle | `Sage100` / `Sage500` | plein |
  | projet hors solution | rectangle | `Graphite100` / `Graphite500` | tireté |
  | projet introuvable | rectangle | `Red100` / `Red500` | tireté |

  **Couleur par dossier de solution** (option cochée par défaut, `SolutionFolderPalette`) : elle remplace le bleu
  et le vert des projets de la solution, tests compris.
  - Chaque dossier de premier niveau reçoit une famille de la palette, par ordre alphabétique des dossiers de toute
    la solution. La couleur d’un dossier ne change donc pas quand des projets sont masqués. Les familles sont, dans
    l’ordre : Teal, Rose, Amber, Lavender, Lime, Terracotta, Cyan, Indigo, Purple, Sage, Orange, Yellow, reprises
    au-delà.
  - La profondeur du sous-dossier fonce la nuance, sur 5 niveaux (fond / contour) : 100/300, 100/400, 200/400,
    200/500, 300/500. Les niveaux plus profonds gardent la dernière nuance.
  - Un projet à la racine de la solution reste bleu. Les projets hors solution et introuvables gardent le gris et le
    rouge tiretés.

  Un projet qui affiche des paquets garde ces couleurs, en forme de note. Le texte est toujours `Graphite500`
  (lisible sur ces fonds clairs, quel que soit le thème). La taille suit la place occupée par le texte, mesurée par
  `IAnalysisTextMeasurer` (contrat d’`ArchiViewer.Analysis`, injecté dans `DependencyDiagramBuilder`) :
  - par défaut, une estimation prudente (`EstimatedAnalysisTextMeasurer`, 9 et 7,5 px par caractère) ;
  - dans l’application, `WpfAnalysisTextMeasurer` mesure avec la police du diagramme (`FormattedText`, utilisable
    hors du fil de l’interface, largeurs en cache) ;
  - le texte dispose de la largeur − 48 dans un rectangle, − 20 dans une note, comme sur le canevas, plus une réserve
    de 4 px ; la largeur reste entre 160 et 420, au-delà le texte passe à la ligne ;
  - la hauteur d’une note est aussi recalculée à l’ouverture avec la police réelle.
- **Groupes** : un par dossier de solution qui contient au moins deux projets affichés.
- **Déterminisme** : les identifiants des formes, des liens et des groupes sont des empreintes du chemin relatif
  du projet ou du nom du dossier. Analyser deux fois la même solution donne le même
  document, ce qui permettra plus tard de comparer deux analyses.

## Options (`DependencyDiagramOptions`)

| Option | Défaut | Effet |
|---|---|---|
| `IncludePackages` | vrai | paquets NuGet listés dans la forme de leur projet |
| `ExcludedPackagePrefixes` | aucun | paquets masqués par préfixe, casse ignorée (`"System."`) |
| `IncludeTestProjects` | vrai | projets de tests affichés |
| `IncludeExternalProjects` | vrai | projets hors solution affichés |
| `ShowTargetFrameworks` | vrai | frameworks cibles sous le nom du projet |
| `GroupBySolutionFolder` | vrai | groupes par dossier de solution |
| `MaximumNodesPerRow` | 8 | largeur maximale d’une rangée |

## Tests

`tests/ArchiViewer.Tests/Presentation/` : `CodeAnalysisTests` (parcours complet avec un faux langage
`FakeCodeAnalyzer`, et une vraie solution), `AnalysisDialogTests`, `StartPageTests`.

`tests/ArchiViewer.Tests/Analysis/` : lecteurs de solution et de projet sur des fichiers écrits dans un dossier
temporaire (`SolutionWorkspace`), analyse et diagramme de la solution ArchiViewer elle-même (aucun avertissement,
diagramme valide, sans chevauchement).
