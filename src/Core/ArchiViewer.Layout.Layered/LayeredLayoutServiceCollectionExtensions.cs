using ArchiViewer.Geometry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Layout.Layered;

/// <summary>Enregistrement du moteur « arbre de dépendances ».</summary>
public static class LayeredLayoutServiceCollectionExtensions
{
    /// <summary>Ajoute le moteur au catalogue de mise en page (et la géométrie des liens dont il a besoin pour évaluer).</summary>
    public static IServiceCollection AddArchiViewerLayeredLayout(this IServiceCollection services, LayeredLayoutOptions? options = null)
    {
        services.AddArchiViewerGeometry();
        services.AddArchiViewerLayout();
        services.TryAddSingleton(options ?? new LayeredLayoutOptions());
        services.AddLayoutEngine<LayeredLayoutEngine>();
        return services;
    }
}
