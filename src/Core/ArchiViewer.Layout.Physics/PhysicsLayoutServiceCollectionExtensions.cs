using ArchiViewer.Geometry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Layout.Physics;

/// <summary>Enregistrement du moteur de mise en page physique.</summary>
public static class PhysicsLayoutServiceCollectionExtensions
{
    /// <summary>
    /// Ajoute le moteur physique au catalogue de mise en page (et la géométrie des liens dont il a besoin pour évaluer).
    /// Des réglages peuvent être fournis ; sinon les valeurs par défaut de <see cref="PhysicsLayoutOptions"/> s’appliquent.
    /// </summary>
    public static IServiceCollection AddArchiViewerPhysicsLayout(this IServiceCollection services, PhysicsLayoutOptions? options = null)
    {
        services.AddArchiViewerGeometry();
        services.AddArchiViewerLayout();
        services.TryAddSingleton(options ?? new PhysicsLayoutOptions());
        services.AddLayoutEngine<PhysicsLayoutEngine>();
        return services;
    }
}
