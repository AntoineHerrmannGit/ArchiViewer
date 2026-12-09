using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Export;

namespace ArchiViewer.Persistence.Files;

/// <summary>Lecture, enregistrement et export de diagrammes sur disque.</summary>
public interface IDiagramFileService
{
    /// <exception cref="InvalidDataException">Le fichier n’est pas un diagramme valide.</exception>
    /// <exception cref="IOException">Erreur de lecture.</exception>
    /// <exception cref="UnauthorizedAccessException">Accès refusé.</exception>
    DiagramDocument Load(string path);

    /// <summary>Enregistre le document (écriture atomique).</summary>
    void Save(string path, DiagramDocument document);

    /// <summary>Exporte le document (écriture atomique).</summary>
    void Export(string path, DiagramDocument document, IDiagramExporter exporter);
}
