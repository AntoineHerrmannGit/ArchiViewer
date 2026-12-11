using Microsoft.Extensions.DependencyInjection;
using ArchiViewer.Analysis.Text;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Analysis;

/// <summary>Enregistrement du catalogue des langages d’analyse.</summary>
public static class AnalysisServiceCollectionExtensions
{
    /// <summary>
    /// Catalogue (vide tant qu’aucun langage n’est enregistré) et estimation de la taille du texte (l’interface
    /// graphique peut la remplacer par une mesure exacte).
    /// </summary>
    public static IServiceCollection AddArchiViewerAnalysis(this IServiceCollection services)
    {
        services.TryAddSingleton<ICodeAnalyzerCatalog, CodeAnalyzerCatalog>();
        services.TryAddSingleton<IAnalysisTextMeasurer>(EstimatedAnalysisTextMeasurer.Instance);
        return services;
    }

    /// <summary>Ajoute un langage au catalogue.</summary>
    public static IServiceCollection AddCodeAnalyzer<TAnalyzer>(this IServiceCollection services)
        where TAnalyzer : class, ICodeAnalyzer
    {
        services.AddArchiViewerAnalysis();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ICodeAnalyzer, TAnalyzer>());
        return services;
    }
}
