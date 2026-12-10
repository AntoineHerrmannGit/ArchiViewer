namespace ArchiViewer.Persistence.Import;

/// <summary>
/// Import d’un diagramme depuis un format texte. Ajouter un format revient à implémenter cette interface et à
/// l’enregistrer : il apparaît alors dans le menu Fichier › Importer.
/// </summary>
public interface IDiagramImporter
{
    /// <summary>Identifiant stable, par exemple « dot ».</summary>
    string Id { get; }

    /// <summary>Nom du format affiché à l’utilisateur, par exemple « DOT ».</summary>
    string FormatName { get; }

    /// <summary>Filtre de la boîte de dialogue, par exemple « Graphviz DOT (*.dot;*.gv)|*.dot;*.gv ».</summary>
    string FileFilter { get; }

    /// <summary>Ordre d’apparition dans le menu.</summary>
    int Order { get; }

    /// <summary>Lit le texte ; le document rendu est ensuite validé par l’appelant.</summary>
    /// <exception cref="InvalidDataException">Le texte n’est pas lisible dans ce format.</exception>
    DiagramImport Import(string text);
}
