using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Persistence.Files;
using ArchiViewer.Persistence.Json;
using ArchiViewer.Persistence.Migrations;
using ArchiViewer.Persistence.Validation;
using ArchiViewer.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Persistence;

/// <summary>Enregistrement des services de persistance.</summary>
public static class PersistenceServiceCollectionExtensions
{
    /// <summary>
    /// Enregistre le format JSON (validation, conversion des anciens formats), les exports
    /// JSON et DOT, leur catalogue et le service de fichiers.
    /// </summary>
    public static IServiceCollection AddArchiViewerPersistence(this IServiceCollection services)
    {
        services.AddArchiViewerStorage();

        services.TryAddSingleton<IDiagramValidator, DiagramValidator>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramFormatMigration, TransparentFillingMigration>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramFormatMigration, MultiTargetEdgeMigration>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramFormatMigration, FormatVersion2Migration>());
        services.TryAddSingleton<IDiagramFormatConverter, DiagramFormatConverter>();
        services.TryAddSingleton<IDiagramSerializer, JsonDiagramSerializer>();

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramExporter, JsonDiagramExporter>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramExporter, DotDiagramExporter>());
        services.TryAddSingleton<IDiagramExporterCatalog, DiagramExporterCatalog>();

        services.TryAddSingleton<IDiagramFileService, DiagramFileService>();
        return services;
    }
}
