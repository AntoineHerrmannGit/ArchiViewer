using ArchiViewer.Analysis.DotNet.Model;

namespace ArchiViewer.Analysis.DotNet.Diagram;

/// <summary>Contenu du diagramme de dépendances.</summary>
public sealed record DependencyDiagramOptions
{
    public static DependencyDiagramOptions Default { get; } = new();

    /// <summary>Paquets NuGet affichés, chacun dans la forme du projet qui le déclare.</summary>
    public bool IncludePackages { get; init; } = true;

    /// <summary>Paquets masqués : identifiant qui commence par l’un de ces préfixes (casse ignorée), par exemple « System. ».</summary>
    public IReadOnlyList<string> ExcludedPackagePrefixes { get; init; } = [];

    /// <summary>Projets de tests affichés.</summary>
    public bool IncludeTestProjects { get; init; } = true;

    /// <summary>Projets hors de la solution, atteints par une référence de projet, affichés.</summary>
    public bool IncludeExternalProjects { get; init; } = true;

    /// <summary>Frameworks cibles affichés sous le nom de chaque projet.</summary>
    public bool ShowTargetFrameworks { get; init; } = true;

    /// <summary>Un groupe par dossier de solution contenant au moins deux projets affichés.</summary>
    public bool GroupBySolutionFolder { get; init; } = true;

    /// <summary>
    /// Projets de la solution coloriés selon leur dossier de solution (<see cref="SolutionFolderPalette"/>) ; sinon,
    /// bleus, et verts pour les projets de tests.
    /// </summary>
    public bool ColorBySolutionFolder { get; init; } = true;

    /// <summary>Nombre maximal de formes par rangée ; une couche plus large est répartie sur plusieurs rangées.</summary>
    public int MaximumNodesPerRow { get; init; } = 8;

    public bool IsProjectShown(ProjectModel project) =>
        (IncludeTestProjects || !project.IsTestProject) && (IncludeExternalProjects || project.IsInSolution);

    public bool IsPackageShown(string packageId) =>
        IncludePackages &&
        !ExcludedPackagePrefixes.Any(prefix => packageId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
}
