using ArchiViewer.Analysis.DotNet.Model;
using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Analysis.DotNet.Diagram;

/// <summary>Construit le diagramme de dépendances d’une solution analysée.</summary>
public interface IDependencyDiagramBuilder
{
    /// <summary>
    /// Diagramme de dépendances modifiable, qui respecte les règles du format (coordonnées ≥ 0, groupes ≥ 2, aucune
    /// dépendance circulaire).
    /// </summary>
    /// <exception cref="InvalidDataException">Des projets se référencent en boucle.</exception>
    DiagramDocument Build(SolutionModel solution, DependencyDiagramOptions? options = null);
}
