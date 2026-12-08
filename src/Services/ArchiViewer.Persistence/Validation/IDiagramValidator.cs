using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Persistence.Validation;

/// <summary>Vérifie qu’un document respecte le format ArchiViewer.</summary>
public interface IDiagramValidator
{
    /// <exception cref="InvalidDataException">Le document est invalide.</exception>
    void Validate(DiagramDocument document);
}
