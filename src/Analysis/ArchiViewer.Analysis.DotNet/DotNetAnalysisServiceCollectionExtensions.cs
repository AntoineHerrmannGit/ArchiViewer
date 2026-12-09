using ArchiViewer.Analysis.DotNet.Diagram;
using ArchiViewer.Analysis.DotNet.Reading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Analysis.DotNet;

/// <summary>Enregistrement du langage « .NET ».</summary>
public static class DotNetAnalysisServiceCollectionExtensions
{
    /// <summary>
    /// Enregistre la lecture des solutions (.sln, .slnx), la construction du diagramme de dépendances, et ajoute le
    /// langage « .NET » au catalogue des analyses.
    /// </summary>
    public static IServiceCollection AddArchiViewerDotNetAnalysis(this IServiceCollection services)
    {
        services.TryAddSingleton<ISolutionAnalyzer, SolutionAnalyzer>();
        services.TryAddSingleton<IDependencyDiagramBuilder, DependencyDiagramBuilder>();
        services.AddCodeAnalyzer<DotNetSolutionAnalyzer>();
        return services;
    }
}
