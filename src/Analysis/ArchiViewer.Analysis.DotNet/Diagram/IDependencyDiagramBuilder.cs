using ArchiViewer.Analysis.DotNet.Model;
using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Analysis.DotNet.Diagram;

/// <summary>Construit le diagramme de dépendances d’une solution analysée.</summary>
public interface IDependencyDiagramBuilder
{
    /// <summary>Diagramme ordinaire, modifiable, qui respecte les règles du format (coordonnées ≥ 0, groupes ≥ 2).</summary>
    DiagramDocument Build(SolutionModel solution, DependencyDiagramOptions? options = null);
}
