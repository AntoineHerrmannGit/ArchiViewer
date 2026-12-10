using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Persistence.Import;

/// <summary>Import d’un diagramme ArchiViewer (JSON) : une copie, sans lien avec le fichier d’origine.</summary>
public sealed class JsonDiagramImporter(IDiagramSerializer serializer) : IDiagramImporter
{
    public string Id => "json";
    public string FormatName => "JSON";
    public string FileFilter => "Diagramme ArchiViewer (*.json)|*.json";
    public int Order => 0;

    public DiagramImport Import(string text) => new(serializer.Deserialize(text), NeedsLayout: false);
}
