using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Persistence.Export;

/// <summary>
/// Export d’un document vers un format texte. Ajouter un format revient à implémenter
/// cette interface et à l’enregistrer : il apparaît alors dans le menu d’export.
/// </summary>
public interface IDiagramExporter
{
    /// <summary>Identifiant stable, par exemple « dot ».</summary>
    string Id { get; }

    /// <summary>Nom du format affiché à l’utilisateur, par exemple « DOT ».</summary>
    string FormatName { get; }

    /// <summary>Filtre de la boîte de dialogue, par exemple « Graphviz DOT (*.dot)|*.dot ».</summary>
    string FileFilter { get; }

    /// <summary>Extension par défaut, point compris.</summary>
    string DefaultExtension { get; }

    /// <summary>Ordre d’apparition dans le menu.</summary>
    int Order { get; }

    string Export(DiagramDocument document);
}
