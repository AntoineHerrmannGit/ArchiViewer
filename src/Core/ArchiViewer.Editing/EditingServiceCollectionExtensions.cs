using ArchiViewer.Geometry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Editing;

/// <summary>Enregistrement de l’édition de diagrammes.</summary>
public static class EditingServiceCollectionExtensions
{
    /// <summary>
    /// Enregistre l’éditeur (un document par application) et la géométrie dont il dépend.
    /// L’interface graphique doit enregistrer un <see cref="Text.INodeTextMeasurer"/>.
    /// </summary>
    public static IServiceCollection AddArchiViewerEditing(this IServiceCollection services)
    {
        services.AddArchiViewerGeometry();
        services.TryAddSingleton<DiagramEditor>();
        return services;
    }
}
