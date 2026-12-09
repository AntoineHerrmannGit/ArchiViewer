namespace ArchiViewer.Presentation.Documents;

/// <summary>Source d’un diagramme produit par une analyse de code, et état mémorisé à sa fermeture.</summary>
/// <param name="AnalyzerId">Langage d’analyse.</param>
/// <param name="SourcePath">Source analysée (fichier ou dossier).</param>
/// <param name="Options">Options de l’analyse.</param>
/// <param name="SnapshotId">État du diagramme mémorisé pour la page d’accueil.</param>
public sealed record AnalysisOrigin(string AnalyzerId, string SourcePath, IReadOnlyDictionary<string, string> Options, Guid SnapshotId);
