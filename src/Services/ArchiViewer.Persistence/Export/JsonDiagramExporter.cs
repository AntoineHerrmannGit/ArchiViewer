using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Persistence.Export;

/// <summary>Copie JSON du document, au format ArchiViewer.</summary>
public sealed class JsonDiagramExporter(IDiagramSerializer serializer) : IDiagramExporter
{
    public string Id => "json";
    public string FormatName => "JSON";
    public string FileFilter => "Diagramme ArchiViewer (*.json)|*.json";
    public string DefaultExtension => ".json";
    public int Order => 0;

    public string Export(DiagramDocument document) => serializer.Serialize(document);
}
