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

/// <summary>Projet MSBuild (.csproj, .vbproj, .fsproj).</summary>
/// <param name="Name">Nom du projet : nom donné par la solution, sinon nom du fichier sans extension.</param>
/// <param name="Path">Chemin complet du fichier de projet.</param>
/// <param name="SolutionFolder">Dossier de solution, chemin séparé par « / » (« Core/Outils »), ou null.</param>
/// <param name="IsInSolution">Faux pour un projet seulement atteint par une référence de projet.</param>
/// <param name="IsLoaded">Faux si le fichier est absent ou illisible : le projet n’a alors aucune dépendance connue.</param>
/// <param name="Sdk">SDK du projet (« Microsoft.NET.Sdk »), ou null pour un ancien format de projet.</param>
/// <param name="TargetFrameworks">Frameworks cibles, dans l’ordre du fichier.</param>
/// <param name="IsTestProject">Projet de tests (propriété <c>IsTestProject</c> ou paquet de test).</param>
/// <param name="ProjectReferences">Chemins complets des projets référencés, sans doublon.</param>
/// <param name="PackageReferences">Paquets NuGet référencés directement, triés par identifiant.</param>
public sealed record ProjectModel(
    string Name,
    string Path,
    string? SolutionFolder,
    bool IsInSolution,
    bool IsLoaded,
    string? Sdk,
    IReadOnlyList<string> TargetFrameworks,
    bool IsTestProject,
    IReadOnlyList<string> ProjectReferences,
    IReadOnlyList<PackageReferenceModel> PackageReferences);

/// <summary>Référence à un paquet NuGet.</summary>
/// <param name="Id">Identifiant du paquet, tel qu’écrit dans le projet.</param>
/// <param name="Version">Version (directe, <c>VersionOverride</c> ou version centrale), ou null si inconnue.</param>
public sealed record PackageReferenceModel(string Id, string? Version);

/// <summary>Problème non bloquant rencontré pendant l’analyse.</summary>
/// <param name="Path">Fichier concerné.</param>
/// <param name="Message">Message destiné à l’utilisateur.</param>
public sealed record AnalysisWarning(string Path, string Message)
{
    public override string ToString() => $"{System.IO.Path.GetFileName(Path)} : {Message}";
}
