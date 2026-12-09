using ArchiViewer.Analysis.DotNet.Model;

namespace ArchiViewer.Analysis.DotNet.Reading;

/// <summary>Analyse d’une solution .NET : lecture de la solution, puis de chaque projet.</summary>
public interface ISolutionAnalyzer
{
    /// <summary>
    /// Lit la solution et ses projets. Les projets référencés hors de la solution sont lus aussi, de proche en proche.
    /// Un projet absent ou illisible devient un avertissement, sans interrompre l’analyse.
    /// </summary>
    /// <exception cref="InvalidDataException">Le fichier de solution n’est pas pris en charge ou est illisible.</exception>
    /// <exception cref="IOException">Le fichier de solution ne peut pas être lu.</exception>
    /// <exception cref="OperationCanceledException">L’analyse a été annulée.</exception>
    SolutionModel Analyze(string solutionPath, CancellationToken cancellation = default);
}
