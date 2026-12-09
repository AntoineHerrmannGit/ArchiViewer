using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Layout;

/// <summary>Enregistrement de la mise en page.</summary>
public static class LayoutServiceCollectionExtensions
{
    /// <summary>Enregistre le catalogue des moteurs (aucun moteur n’est fourni pour l’instant).</summary>
    public static IServiceCollection AddArchiViewerLayout(this IServiceCollection services)
    {
        services.TryAddSingleton<ILayoutEngineCatalog, LayoutEngineCatalog>();
        return services;
    }

    /// <summary>Ajoute un moteur de mise en page au catalogue.</summary>
    public static IServiceCollection AddLayoutEngine<TEngine>(this IServiceCollection services)
        where TEngine : class, ILayoutEngine
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ILayoutEngine, TEngine>());
        return services;
    }
}
