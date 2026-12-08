using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Catalogue des tracés, alimenté par les stratégies enregistrées.</summary>
public sealed class EdgeRouterCatalog : IEdgeRouterCatalog
{
    private readonly Dictionary<EdgeRouting, IEdgeRouter> _routers;

    public EdgeRouterCatalog(IEnumerable<IEdgeRouter> routers)
    {
        _routers = [];
        foreach (var router in routers)
        {
            if (!_routers.TryAdd(router.Routing, router))
                throw new ArgumentException($"Plusieurs stratégies sont enregistrées pour le tracé {router.Routing}.", nameof(routers));
        }
    }

    /// <summary>Catalogue des trois tracés standard (droit, Manhattan, spline).</summary>
    public static EdgeRouterCatalog CreateDefault() =>
        new([new StraightEdgeRouter(), new ManhattanEdgeRouter(), new SplineEdgeRouter()]);

    public IReadOnlyCollection<IEdgeRouter> Routers => _routers.Values;

    public IEdgeRouter Get(EdgeRouting routing) =>
        _routers.TryGetValue(routing, out var router)
            ? router
            : throw new NotSupportedException($"Aucune stratégie n’est enregistrée pour le tracé {routing}.");
}
