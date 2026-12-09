using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Storage;

namespace ArchiViewer.Persistence.Files;

/// <summary>Service de fichiers de diagrammes : toute écriture passe par un fichier temporaire.</summary>
public sealed class DiagramFileService(IDiagramSerializer serializer, IFileStorage storage) : IDiagramFileService
{
    public DiagramDocument Load(string path) => serializer.Deserialize(storage.ReadAllText(path));

    public void Save(string path, DiagramDocument document)
    {
        // Sérialiser avant d’ouvrir le fichier : un document invalide ne touche pas au disque.
        var json = serializer.Serialize(document);
        storage.WriteAllText(path, json);
    }

    public void Export(string path, DiagramDocument document, IDiagramExporter exporter)
    {
        ArgumentNullException.ThrowIfNull(exporter);
        storage.WriteAllText(path, exporter.Export(document));
    }
}
