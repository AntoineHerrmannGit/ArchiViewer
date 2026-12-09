namespace ArchiViewer.Analysis.DotNet.Reading;

/// <summary>Projet déclaré par un fichier de solution.</summary>
/// <param name="Name">Nom du projet dans la solution.</param>
/// <param name="ProjectPath">Chemin complet du fichier de projet.</param>
/// <param name="SolutionFolder">Dossier de solution (« Core/Outils »), ou null à la racine.</param>
public sealed record SolutionEntry(string Name, string ProjectPath, string? SolutionFolder);
