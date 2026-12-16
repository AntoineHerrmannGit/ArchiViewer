# Fichiers, exports et paramètres

## Format des diagrammes (JSON)

Un diagramme est enregistré en JSON indenté, en UTF-8 :

- **Énumérations** : écrites par leur nom (`"Shape": "Ellipse"`) ; un nombre est refusé.
- **Ordre des propriétés** : celui de leur déclaration dans les classes du domaine.
- **Toutes les propriétés modifiables sont écrites**, pour toutes les formes (`Body` et `ShowBodySeparator` aussi,
  même hors des notes), et **toutes sont exigées** à la lecture, avec leur casse exacte.
- **Propriété inconnue** : le fichier est refusé.
- **Propriétés calculées** (`IsText`, `HasImage`…) : jamais écrites.
- **`ImageData`** : octets en Base64.
- **`Icon`** : logo d’une forme « Icône », tracé SVG dans une boîte de 24 × 24 (`IconPath.IsValid`, 8 000 caractères
  au plus) ; `null` pour les autres formes, qui peuvent toutefois garder le logo d’une icône dont on a changé la
  forme. Ajouté le 2026-12-10 : les fichiers existants ont été réécrits avec `"Icon": null`.

```json
{
  "Title": "Demo - Plateforme de réservation",
  "Kind": "Drawing",
  "Nodes": [
    { "Id": "10000000-…-0001", "Title": "Utilisateur", "Body": "", "Shape": "Ellipse",
      "X": 1920, "Y": 2153, "Width": 220, "Height": 128,
      "FillColor": "Sage200", "TextColor": "Graphite500", "BorderColor": "Sage500",
      "BorderStyle": "Solid", "BorderThickness": 2, "Filling": "Watercolor",
      "LayerOrder": 29, "GroupId": null, "ImageData": null },
    { "Id": "…", "Title": "Contraintes", "Body": "Délai < 200 ms.\nIdempotence.", "Shape": "Note",
      "X": 400, "Y": 60, "Width": 220, "Height": 84, "TextAlignment": "Left", "ShowBodySeparator": true, "…": "…" }
  ],
  "Edges": [
    { "Id": "…", "SourceId": "…", "TargetId": "…", "Label": "HTTPS",
      "Direction": "Forward", "Routing": "Spline", "StrokeColor": "Gray", "StrokeStyle": "Solid",
      "LayerOrder": 0, "Waypoints": [ { "X": 180, "Y": 240 } ],
      "SourceAnchor": { "Side": "Right", "Slot": -1 }, "TargetAnchor": null }
  ]
}
```

### Chaîne de lecture

`IDiagramFileService.Load(chemin)` enchaîne trois étapes :

```
IFileStorage.ReadAllText
   └─► System.Text.Json             JSON invalide ou écart au format → InvalidDataException
         │                          « Le fichier n’est pas un diagramme ArchiViewer valide : … »
         └─► IDiagramValidator      règles ci-dessous → InvalidDataException (message destiné à l’utilisateur)
```

### Validation (`DiagramValidator`)

La validation est **stricte** : un fichier qui viole une règle est refusé en entier, rien n’est chargé à moitié.

- **Document** : titre non vide, nature (`Kind` : `Drawing` ou `Dependencies`) définie, listes présentes.
- **Diagramme de dépendances** : aucune dépendance circulaire. Le message cite le cycle : « Le diagramme de
  dépendances contient une dépendance circulaire : A → B → A. » Un lien fléché ou sans flèche fait dépendre sa
  source de sa cible ; un lien à double flèche est une dépendance mutuelle. Un dessin peut contenir des cycles.
- **Formes** :
  - identifiant non vide et unique ;
  - titre et texte (`Body`) présents ;
  - énumérations définies ;
  - nombres finis ;
  - `X`, `Y` ≥ 0 ;
  - `Width`, `Height` > 0 ;
  - `BorderThickness` ≥ 1 ;
  - `LayerOrder` entre 0 et `int.MaxValue / 2` ;
  - couleur de texte absente, ou définie et non transparente.
- **Groupes** : `GroupId` non vide, au moins deux membres.
- **Liens** :
  - identifiant unique ;
  - source et cible existantes ;
  - libellé décalé d’au plus 48 px le long du lien et 24 px perpendiculairement ;
  - points de passage (`Waypoints`) : au plus 4, aux coordonnées finies et ≥ 0 ; aucun pour un lien droit ; en
    Manhattan, deux points voisins alignés (même abscisse ou même ordonnée). Liste vide : tracé automatique.
    Les points viennent d’une mise en page ou d’une poignée déplacée par l’utilisateur ;
  - points d’attache (`SourceAnchor`, `TargetAnchor`) : null (extrémité automatique) ou un côté (`Top`, `Right`,
    `Bottom`, `Left`) et un rang (`Slot`, 0 = milieu du côté, ± 1 tous les 32 px, positif vers la droite ou vers le
    bas ; au plus 1000 en valeur absolue). Un rang qui ne tient plus sur la forme est ramené au dernier qui tient.
    GraphML et CSV les écrivent « côté:rang » (par exemple `Right:-1`).

L’enregistrement valide aussi le document avant d’écrire. Un état invalide ne peut donc jamais être écrit sur le
disque.

### Un seul format

Il n’existe qu’**un** format de diagramme : pas de numéro de version, pas de conversion d’anciens fichiers. Un
fichier écrit par une version antérieure d’ArchiViewer (avec `"Version"`, `AdditionalTargetIds` ou un remplissage
`Transparent`) est refusé ; il faut le réécrire au format actuel.

**Faire évoluer le format** : modifier les classes du domaine, le validateur et les fichiers de démonstration, puis
adapter les tests. Si un jour la compatibilité devient nécessaire, un fichier sans `Version` sera la première
version du format.

### Écriture atomique (`ArchiViewer.Storage`)

`AtomicFileStorage` écrit en trois temps :

1. écrire dans un fichier temporaire caché du même dossier ;
2. le forcer sur le disque ;
3. le renommer en remplaçant la cible (`File.Move(…, overwrite: true)`).

En cas d’erreur, le fichier existant reste intact. Tous les écrits passent par là : diagrammes, exports, PNG,
paramètres.

### Titre à l’enregistrement

Au premier enregistrement d’un document encore intitulé « Diagramme sans titre », le titre prend le nom du
fichier (`DiagramEditor.PrepareTitleForSave`). Si l’écriture échoue, l’ancien titre est rétabli.

## Exports (`IDiagramExporter`)

| Exporteur | Projet | Contenu |
|---|---|---|
| `JsonDiagramExporter` | Persistence | Même JSON que l’enregistrement |
| `DotDiagramExporter` | Persistence | `digraph ArchiViewer { … }` : formes → nœuds (`box`, `ellipse`, `diamond`, `plaintext` pour un texte ou une icône ; note séparée → `record` `{titre|texte}`, sinon `box` avec le titre puis le texte), liens → arcs, libellés, sens et couleurs conservés. `pos="x,y!"` donne le **centre** de la forme en points (¾ de pixel), axe vertical vers le haut, pour `neato -n`. |
| `GraphMlDiagramExporter` | Persistence | GraphML : une clé `<key>` par propriété (`d_…` document, `n_…` forme, `e_…` lien ; le titre d’une forme s’appelle `label`), valeurs nulles omises, images en Base64. Sans perte. |
| `CsvDiagramExporter` | Persistence | Un seul tableau : colonnes `type`, `id`, propriétés du document, des formes, `source`, `target`, propriétés des liens ; séparateur « ; », UTF-8 avec BOM, sans les images. |
| `PngDiagramExporter` | App (WPF) | Image du diagramme entier ; voir [Géométrie et rendu](geometrie-rendu.md) |

Pour ajouter un format sans WPF :

1. implémenter `IDiagramExporter` (nom, filtre, extension, `Export`) ;
2. l’enregistrer dans `AddArchiViewerPersistence()`.

Le menu **Fichier** liste automatiquement les exporteurs du catalogue.

### Propriétés échangées (`Interchange/`)

GraphML et CSV ne listent pas les propriétés à la main : `InterchangeProperties` prend par réflexion toutes les
propriétés modifiables du domaine, dans l’ordre du JSON, sauf celles que le format porte autrement (identifiants,
extrémités, listes). Une propriété ajoutée au domaine est donc échangée sans autre changement. `InterchangeText`
les écrit sans perte (culture invariante, `R` pour les nombres, énumérations par leur nom, points « x,y x,y »).

## Imports (`IDiagramImporter`)

| Importateur | Ordre | Contenu |
|---|---|---|
| `JsonDiagramImporter` | 0 | Le JSON d’ArchiViewer, comme Ouvrir, mais sans lien avec le fichier |
| `DotDiagramImporter` | 10 | Sous-ensemble de DOT (`Import/Dot/` : `DotTokenizer`, `DotReader`) : nœuds, chaînes `a -> b -> c`, attributs par défaut (portée des sous-graphes), `label` (`\n`, `\N`, enregistrements, HTML simple), `shape` (dont `triangle`, `hexagon`, `octagon`, `parallelogram`, `cylinder`, `tab` → document ; le nuage n’a pas d’équivalent DOT et s’exporte en `ellipse`), `color` / `fillcolor` / `fontcolor` (`ColorMatcher` : couleur la plus proche de la palette), `style`, `penwidth`, `width` / `height`, `pos`, `dir`, `cluster` → groupe (2 formes au moins) |
| `GraphMlDiagramImporter` | 20 | Clés reconnues par leur nom, sans casse ; clés inconnues ignorées ; `edgedefault` et `directed` |
| `CsvDiagramImporter` | 30 | Séparateur « ; », « , » ou tabulation ; en-têtes sans casse ni accents, alias français (`Titre`, `Cible`, `Libellé`…) ; sans colonne `type`, une ligne avec source et cible est un lien ; extrémités par identifiant puis par titre, formes créées au besoin |

- **Identifiants étrangers** (`ForeignIds`) : un GUID est gardé, tout autre identifiant (« n0 », « A ») reçoit un
  GUID neuf.
- **Placement** (`ImportPlacement`) : des positions négatives (DOT) sont décalées pour commencer à la marge ; les
  formes sans position sont posées en grille sous les autres, et `DiagramImport.NeedsLayout` le signale.
- **Validation** : `DiagramFileService.Import` valide le document comme un fichier ouvert. Les erreurs de lecture
  deviennent des `InvalidDataException` dont le message situe l’erreur (« ligne 3 : … »).
- **Interface** (`MainWindowViewModel.Import.cs`) : nouvel onglet (`DocumentViewModel.ImportedFrom` donne son nom),
  `DiagramEditor.MarkUnsaved()` le rend « modifié », puis le moteur conseillé range les formes si `NeedsLayout`.
  Message : « Import DOT : fichier.dot — bilan de l’optimisation ».

Pour ajouter un format : implémenter `IDiagramImporter`, l’enregistrer par `TryAddEnumerable` ; le sous-menu
**Fichier › Importer** le liste.

## Paramètres utilisateur (`ArchiViewer.Settings`)

Le fichier est `%AppData%\ArchiViewer\settings.json`. Un autre chemin peut être passé à
`AddArchiViewerSettings(chemin)` ; les tests le font. Son contenu est un `UserSettings` (record immuable, mis à jour
par `with`) :

| Propriété | Défaut | Rôle |
|---|---|---|
| `DefaultTheme` | `Light` | Thème au démarrage |
| `ApplicationFontFamily` / `DiagramFontFamily` | `Segoe UI` | Polices de l’interface et des diagrammes |
| `ShowCanvasGrid` | `true` | Grille du canevas |
| `TabPlacement` | `Top` | Barre d’onglets : `Top`, `Left`, `Right` |
| `OpenTabs` | `[]` | Onglets rouverts au démarrage, dans l’ordre : diagrammes et analyses (`RecentItem` ; une analyse exige `SnapshotId`) |
| `ActiveTabIndex` | `null` | Position de l’onglet actif dans `OpenTabs` |
| `LastDocumentPath` | `null` | Dernier document actif |
| `RecentItems` | `[]` | Fichiers récents de la page d’accueil (`RecentItem`) |
| `LastAnalyzerId` | `null` | Dernier langage d’analyse choisi |
| `OptimizeAfterAnalysis` | `true` | Optimiser le résultat d’une analyse |
| `AnalysisOptions` | `{}` | Options d’analyse par langage : identifiant → (clé d’option → valeur) |

### Fichiers récents (`RecentItem`, `RecentItems`)

- **Entrée** : `Kind` (`Diagram` ou `Analysis`), `Path` (fichier ou source analysée), et pour une analyse
  `AnalyzerId`, `Options` et `SnapshotId`.
- **Identité** : même genre, même langage et même chemin complet, casse ignorée. Repousser une entrée existante la
  remonte en tête.
- **Limite** : `RecentItems.MaximumCount` = 10. `Push` renvoie aussi les entrées évincées : la coquille supprime
  l’état des analyses qui ne sont plus référencées.
- **État d’une analyse** : le diagramme tel qu’à la dernière fermeture, au format JSON ordinaire, dans
  `Analyses\{SnapshotId:N}.json` à côté de `settings.json` (`IAnalysisSnapshotStore`). Un état absent ou invalide
  est ignoré : l’analyse est relancée.
- **Au démarrage**, rouvrir les onglets ne change pas l’ordre des récents.

`JsonUserSettingsStore` :

- **Validation** : la lecture est stricte, comme pour les diagrammes. Les énumérations sont lues par des
  convertisseurs dédiés qui refusent les valeurs inconnues, et les chemins doivent être non vides.
- **Fichier absent** : on prend les valeurs par défaut.
- **Fichier invalide** : la coquille ignore aussi l’erreur et repart des valeurs par défaut. Le fichier invalide
  n’est réécrit qu’au prochain changement de paramètre.
- **Égalité** : `UserSettings` redéfinit `Equals`. Un record compare une liste par référence ; ici on compare son
  contenu (`SequenceEqual`).
