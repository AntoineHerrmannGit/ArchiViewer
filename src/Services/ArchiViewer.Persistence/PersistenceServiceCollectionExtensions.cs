using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Persistence.Files;
using ArchiViewer.Persistence.Import;
using ArchiViewer.Persistence.Json;
using ArchiViewer.Persistence.Validation;
using ArchiViewer.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Persistence;

/// <summary>Enregistrement des services de persistance.</summary>
public static class PersistenceServiceCollectionExtensions
{
    /// <summary>
    /// Enregistre le format JSON (sérialisation stricte, validation), les exports et imports
    /// JSON, GraphML, CSV et DOT, leurs catalogues et le service de fichiers.
    /// </summary>
    public static IServiceCollection AddArchiViewerPersistence(this IServiceCollection services)
    {
        services.AddArchiViewerStorage();

        services.TryAddSingleton<IDiagramValidator, DiagramValidator>();
        services.TryAddSingleton<IDiagramSerializer, JsonDiagramSerializer>();

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramExporter, JsonDiagramExporter>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramExporter, DotDiagramExporter>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramExporter, GraphMlDiagramExporter>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramExporter, CsvDiagramExporter>());
        services.TryAddSingleton<IDiagramExporterCatalog, DiagramExporterCatalog>();

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramImporter, JsonDiagramImporter>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramImporter, DotDiagramImporter>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramImporter, GraphMlDiagramImporter>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramImporter, CsvDiagramImporter>());
        services.TryAddSingleton<IDiagramImporterCatalog, DiagramImporterCatalog>();

        services.TryAddSingleton<IDiagramFileService, DiagramFileService>();
        return services;
    }
}
