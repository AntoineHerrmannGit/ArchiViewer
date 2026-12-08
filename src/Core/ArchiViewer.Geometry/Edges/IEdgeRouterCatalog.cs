using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Catalogue des tracés de liens disponibles.</summary>
public interface IEdgeRouterCatalog
{
    IReadOnlyCollection<IEdgeRouter> Routers { get; }

    /// <summary>Stratégie du tracé demandé.</summary>
    /// <exception cref="NotSupportedException">Aucune stratégie n’est enregistrée pour ce tracé.</exception>
    IEdgeRouter Get(EdgeRouting routing);
}
