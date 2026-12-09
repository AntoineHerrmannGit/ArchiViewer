namespace ArchiViewer.Analysis;

/// <summary>Nature de la source d’une analyse.</summary>
public enum AnalysisSourceKind
{
    /// <summary>Un fichier (solution .sln, CMakeLists.txt…), reconnu par son extension ou son nom.</summary>
    File,

    /// <summary>Un dossier (projet Python sans fichier central…).</summary>
    Folder
}

/// <summary>
/// Analyse d’un code source qui produit un diagramme ordinaire. Un langage = une implémentation, enregistrée par
/// <see cref="AnalysisServiceCollectionExtensions.AddCodeAnalyzer{TAnalyzer}"/>. L’interface affiche les options
/// décrites par <see cref="Options"/> sans connaître le langage : ajouter un langage ne modifie pas l’interface.
/// </summary>
public interface ICodeAnalyzer
{
    /// <summary>Identifiant stable, mémorisé dans les paramètres (« dotnet »).</summary>
    string Id { get; }

    /// <summary>Nom affiché dans la liste des langages (« .NET »).</summary>
    string Name { get; }

    /// <summary>Description de la source attendue (« Solution .sln ou .slnx »).</summary>
    string SourceDescription { get; }

    AnalysisSourceKind SourceKind { get; }

    /// <summary>
    /// Pour une source fichier : extensions (« .sln ») ou noms complets (« CMakeLists.txt ») reconnus, casse ignorée.
    /// </summary>
    IReadOnlyList<string> FilePatterns { get; }

    /// <summary>Options propres à ce langage, dans l’ordre d’affichage.</summary>
    IReadOnlyList<AnalysisOption> Options { get; }

    /// <summary>
    /// Analyse la source et construit le diagramme. Synchrone : l’appelant le lance en arrière-plan ; l’annulation
    /// est vérifiée régulièrement.
    /// </summary>
    /// <exception cref="InvalidDataException">Source non prise en charge ou illisible.</exception>
    /// <exception cref="IOException">Source inaccessible.</exception>
    /// <exception cref="UnauthorizedAccessException">Accès refusé.</exception>
    /// <exception cref="OperationCanceledException">Analyse annulée.</exception>
    AnalysisResult Analyze(string sourcePath, AnalysisOptionValues options, CancellationToken cancellation = default);
}
