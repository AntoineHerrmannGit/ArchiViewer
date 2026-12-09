namespace ArchiViewer.Analysis.DotNet.Model;

/// <summary>
/// Structure d’une solution .NET, indépendante du diagramme : projets, références entre projets, paquets NuGet,
/// et avertissements rencontrés pendant la lecture. Les listes sont dans un ordre déterministe.
/// </summary>
/// <param name="Name">Nom de la solution (nom du fichier sans extension).</param>
/// <param name="Path">Chemin complet du fichier de solution.</param>
/// <param name="Projects">Projets de la solution dans leur ordre d’apparition, puis projets référencés hors solution.</param>
/// <param name="Warnings">Problèmes non bloquants : fichier absent ou illisible, valeur non résolue…</param>
public sealed record SolutionModel(
    string Name,
    string Path,
    IReadOnlyList<ProjectModel> Projects,
    IReadOnlyList<AnalysisWarning> Warnings)
{
    /// <summary>Projet par chemin complet, sans tenir compte de la casse.</summary>
    public ProjectModel? FindProject(string path) =>
        Projects.FirstOrDefault(project => string.Equals(project.Path, path, StringComparison.OrdinalIgnoreCase));
}
