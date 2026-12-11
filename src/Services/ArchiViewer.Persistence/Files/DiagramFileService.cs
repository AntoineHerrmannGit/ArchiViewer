using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Persistence.Import;
using ArchiViewer.Persistence.Validation;
using ArchiViewer.Storage;

namespace ArchiViewer.Persistence.Files;

/// <summary>Service de fichiers de diagrammes : toute écriture passe par un fichier temporaire.</summary>
public sealed class DiagramFileService(IDiagramSerializer serializer, IFileStorage storage, IDiagramValidator validator) : IDiagramFileService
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

    public DiagramImport Import(string path, IDiagramImporter importer)
    {
        ArgumentNullException.ThrowIfNull(importer);
        var text = storage.ReadAllText(path);
        DiagramImport result;
        try
        {
            result = importer.Import(text);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException or OverflowException or System.Xml.XmlException)
        {
            throw new InvalidDataException(exception.Message, exception);
        }

        validator.Validate(result.Document);
        return result;
    }
}
