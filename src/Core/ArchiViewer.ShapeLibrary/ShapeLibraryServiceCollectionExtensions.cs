using ArchiViewer.ShapeLibrary.Libraries;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.ShapeLibrary;

/// <summary>Enregistrement des bibliothèques de formes.</summary>
public static class ShapeLibraryServiceCollectionExtensions
{
    /// <summary>Enregistre le catalogue et les bibliothèques fournies avec l’application.</summary>
    public static IServiceCollection AddArchiViewerShapeLibrary(this IServiceCollection services)
    {
        services.TryAddSingleton<IShapeLibraryCatalog, ShapeLibraryCatalog>();
        services.AddShapeLibrary<BasicShapesLibrary>();
        services.AddShapeLibrary<InfrastructureLibrary>();
        services.AddShapeLibrary<ClientsLibrary>();
        services.AddShapeLibrary<SecurityLibrary>();
        services.AddShapeLibrary<CodeStructureLibrary>();
        services.AddShapeLibrary<DecisionsPipelinesLibrary>();
        return services;
    }

    /// <summary>Ajoute une bibliothèque de formes au catalogue.</summary>
    public static IServiceCollection AddShapeLibrary<TLibrary>(this IServiceCollection services)
        where TLibrary : class, IShapeLibrary
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IShapeLibrary, TLibrary>());
        return services;
    }
}
