namespace ArchiViewer.Domain.Diagrams;

/// <summary>Conversion d’un document vers son format de stockage et inversement.</summary>
public interface IDiagramSerializer
{
    /// <summary>Valide puis sérialise le document.</summary>
    /// <exception cref="InvalidDataException">Le document est invalide.</exception>
    string Serialize(DiagramDocument document);

    /// <summary>Lit, convertit les anciens formats et valide un document.</summary>
    /// <exception cref="InvalidDataException">Le contenu n’est pas un diagramme valide.</exception>
    DiagramDocument Deserialize(string content);
}
