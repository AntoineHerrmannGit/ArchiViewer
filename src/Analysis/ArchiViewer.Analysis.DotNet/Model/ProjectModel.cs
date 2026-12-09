namespace ArchiViewer.Analysis.DotNet.Model;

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
