using ArchiViewer.Geometry.Edges;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Geometry;

/// <summary>Enregistrement des services de géométrie.</summary>
public static class GeometryServiceCollectionExtensions
{
    /// <summary>Enregistre les trois tracés standard, leur catalogue et le calcul des liens.</summary>
    public static IServiceCollection AddArchiViewerGeometry(this IServiceCollection services)
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IEdgeRouter, StraightEdgeRouter>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IEdgeRouter, ManhattanEdgeRouter>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IEdgeRouter, SplineEdgeRouter>());
        services.TryAddSingleton<IEdgeRouterCatalog, EdgeRouterCatalog>();
        services.TryAddSingleton<IEdgeShapeBuilder, EdgeShapeBuilder>();
        return services;
    }
}
