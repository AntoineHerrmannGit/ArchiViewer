using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Storage;

/// <summary>Enregistrement de l’accès aux fichiers.</summary>
public static class StorageServiceCollectionExtensions
{
    /// <summary>Enregistre l’accès aux fichiers avec écriture atomique.</summary>
    public static IServiceCollection AddArchiViewerStorage(this IServiceCollection services)
    {
        services.TryAddSingleton<IFileStorage, AtomicFileStorage>();
        return services;
    }
}
