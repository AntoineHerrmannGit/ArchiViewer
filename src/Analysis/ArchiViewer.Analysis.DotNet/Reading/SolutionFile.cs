namespace ArchiViewer.Analysis.DotNet.Reading;

/// <summary>Contenu utile d’un fichier de solution.</summary>
/// <param name="Projects">Projets MSBuild pris en charge, dans l’ordre du fichier.</param>
/// <param name="IgnoredEntries">Entrées ignorées (type de projet non pris en charge), par leur chemin.</param>
public sealed record SolutionFile(IReadOnlyList<SolutionEntry> Projects, IReadOnlyList<string> IgnoredEntries);
