using ArchiViewer.Analysis.DotNet.Diagram;
using ArchiViewer.Analysis.DotNet.Model;
using ArchiViewer.Analysis.DotNet.Reading;
using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Analysis.DotNet;

/// <summary>Diagramme produit et analyse dont il est issu (avertissements compris).</summary>
public sealed record SolutionDiagram(DiagramDocument Document, SolutionModel Solution);

/// <summary>Point d’entrée du module : d’un fichier de solution à un diagramme de dépendances.</summary>
public interface ISolutionDiagramGenerator
{
    /// <summary>
    /// Analyse la solution puis construit son diagramme. Le traitement est synchrone et vérifie l’annulation entre
    /// deux projets : l’appelant le lance en arrière-plan.
    /// </summary>
    /// <exception cref="InvalidDataException">Le fichier de solution n’est pas pris en charge ou est illisible.</exception>
    /// <exception cref="IOException">Le fichier de solution ne peut pas être lu.</exception>
    /// <exception cref="OperationCanceledException">L’analyse a été annulée.</exception>
    SolutionDiagram Generate(string solutionPath, DependencyDiagramOptions? options = null, CancellationToken cancellation = default);
}

/// <inheritdoc />
public sealed class SolutionDiagramGenerator(ISolutionAnalyzer analyzer, IDependencyDiagramBuilder builder) : ISolutionDiagramGenerator
{
    public SolutionDiagram Generate(string solutionPath, DependencyDiagramOptions? options = null, CancellationToken cancellation = default)
    {
        var solution = analyzer.Analyze(solutionPath, cancellation);
        cancellation.ThrowIfCancellationRequested();
        return new SolutionDiagram(builder.Build(solution, options), solution);
    }
}
