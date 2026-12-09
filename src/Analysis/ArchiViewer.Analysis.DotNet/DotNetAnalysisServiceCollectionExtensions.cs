using ArchiViewer.Analysis.DotNet.Diagram;
using ArchiViewer.Analysis.DotNet.Reading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Analysis.DotNet;

/// <summary>Enregistrement du module d’analyse des solutions .NET.</summary>
public static class DotNetAnalysisServiceCollectionExtensions
{
    /// <summary>Enregistre l’analyse des solutions (.sln, .slnx) et la construction de leur diagramme de dépendances.</summary>
    public static IServiceCollection AddArchiViewerDotNetAnalysis(this IServiceCollection services)
    {
        services.TryAddSingleton<ISolutionAnalyzer, SolutionAnalyzer>();
        services.TryAddSingleton<IDependencyDiagramBuilder, DependencyDiagramBuilder>();
        services.TryAddSingleton<ISolutionDiagramGenerator, SolutionDiagramGenerator>();
        return services;
    }
}
