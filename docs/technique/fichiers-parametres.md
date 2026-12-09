# Fichiers, exports et paramètres

## Format des diagrammes (JSON)

Un diagramme est enregistré en JSON indenté, en UTF-8 :

- **Énumérations** : écrites en texte (`"Shape": "Ellipse"`).
- **Ordre des propriétés** : celui de leur déclaration dans les classes du domaine.
- **Propriétés calculées** (`IsText`, `HasImage`…) : jamais écrites.
- **`ImageData`** : octets en Base64.
- **Notes** : `Body` (zone de texte) et `ShowBodySeparator` ne sont écrits que pour une note. `Body` l’est aussi
  pour une autre forme quand il n’est pas vide : c’est le texte d’une ancienne note, gardé si elle redevient une note.

```json
{
  "Version": 2,
  "Title": "Demo - Plateforme de réservation",
  "Nodes": [
    { "Id": "10000000-…-0001", "Title": "Utilisateur", "Shape": "Ellipse",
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
      "ManhattanBendCount": 1, "SplinePointOffsetX": null, "SplinePointOffsetY": null }
  ]
}
```

### Chaîne de lecture

`IDiagramFileService.Load(chemin)` enchaîne quatre étapes :

```
IFileStorage.ReadAllText
   └─► IDiagramFormatConverter.Convert   migrations JSON → JSON, dans l’ordre d’enregistrement
         └─► System.Text.Json             JSON invalide → InvalidDataException « Le fichier n’est pas un JSON valide : … »
               └─► IDiagramValidator      règles ci-dessous → InvalidDataException (message destiné à l’utilisateur)
```

### Validation (`DiagramValidator`)

La validation est **stricte** : un fichier qui viole une règle est refusé en entier, rien n’est chargé à moitié.

- **Document** : `Version` = `DiagramDocument.CurrentVersion` (2), titre non vide, listes présentes.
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
  - source et cibles existantes ;
  - cibles sans doublon ;
  - décalages par paires (X et Y tous deux présents ou tous deux absents, et finis) ;
  - libellé décalé d’au plus 48 px le long du lien et 24 px perpendiculairement ;
  - `ManhattanBendCount` ∈ {1, 2}.

L’enregistrement valide aussi le document avant d’écrire. Un état invalide ne peut donc jamais être écrit sur le
disque.

### Migrations

Une migration (`IDiagramFormatMigration`) transforme le JSON brut (`JsonObject`) **avant** la désérialisation, puis
indique si elle a changé quelque chose. Elle s’enregistre avec `TryAddEnumerable`.

Il en existe trois aujourd’hui :

- **`TransparentFillingMigration`** : l’ancien remplissage `Transparent` (ou `0`) devient un remplissage `Solid`
  avec la couleur de fond `Transparent`.
- **`MultiTargetEdgeMigration`** : les liens multi-cibles (`AdditionalTargetIds`) ont été retirés, car ils ne
  respectaient pas les règles de l’optimiseur.
  - Un ancien lien multi-cibles devient un lien simple par cible, inséré juste après l’original.
  - Le style et le libellé sont conservés, et recopiés sur chaque lien.
  - Les réglages manuels du tracé et la position du libellé sont réinitialisés.
  - Les nouveaux identifiants sont déduits de l’ancien lien et de la cible : rouvrir le même fichier redonne les
    mêmes.
- **`FormatVersion2Migration`** : la version 2 ajoute la forme `Note` (`Body`, `ShowBodySeparator`). Un fichier de
  version 1 n’en contient pas : seul son numéro de version passe à 2. Il est réécrit en version 2 au prochain
  enregistrement, et une version antérieure d’ArchiViewer ne peut plus le lire.

**Faire évoluer le format** :

- **Ajout compatible** (nouvelle propriété avec valeur par défaut) : aucune migration n’est nécessaire.
- **Changement incompatible** :
  1. incrémenter `CurrentVersion` ;
  2. écrire une migration qui convertit l’ancienne version et met à jour `Version` ;
  3. ajouter un test de lecture d’un fichier ancien.

  Un fichier d’une version **plus récente** reste refusé : ArchiViewer ne lit jamais un format qu’il ne connaît pas.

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
| `DotDiagramExporter` | Persistence | `digraph ArchiViewer { … }` : formes → nœuds (`box`, `ellipse`, `diamond`, `plaintext` ; note séparée → `record` `{titre|texte}`, sinon `box` avec le titre puis le texte), liens → arcs (un arc par cible), libellés et sens conservés. Les positions ne sont **pas** exportées : Graphviz recalcule la disposition. |
| `PngDiagramExporter` | App (WPF) | Image du diagramme entier ; voir [Géométrie et rendu](geometrie-rendu.md) |

Pour ajouter un format sans WPF :

1. implémenter `IDiagramExporter` (nom, filtre, extension, `Export`) ;
2. l’enregistrer dans `AddArchiViewerPersistence()`.

Le menu **Fichier** liste automatiquement les exporteurs du catalogue.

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
| `OpenDocumentPaths` | `[]` | Onglets associés à un fichier, rouverts au démarrage |
| `LastDocumentPath` | `null` | Dernier document actif |

`JsonUserSettingsStore` :

- **Validation** : la lecture est stricte, comme pour les diagrammes. Les énumérations sont lues par des
  convertisseurs dédiés qui refusent les valeurs inconnues, et les chemins doivent être non vides.
- **Fichier absent** : on prend les valeurs par défaut.
- **Fichier invalide** : la coquille ignore aussi l’erreur et repart des valeurs par défaut. Le fichier invalide
  n’est réécrit qu’au prochain changement de paramètre.
- **Égalité** : `UserSettings` redéfinit `Equals`. Un record compare une liste par référence ; ici on compare son
  contenu (`SequenceEqual`).
