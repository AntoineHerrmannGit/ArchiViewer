using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Persistence.Import;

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

    /// <summary>Lit un fichier d’un autre format ; le document rendu est validé comme un fichier ouvert.</summary>
    /// <exception cref="InvalidDataException">Le fichier n’est pas lisible dans ce format, ou le diagramme est invalide.</exception>
    /// <exception cref="IOException">Erreur de lecture.</exception>
    /// <exception cref="UnauthorizedAccessException">Accès refusé.</exception>
    DiagramImport Import(string path, IDiagramImporter importer);
}
