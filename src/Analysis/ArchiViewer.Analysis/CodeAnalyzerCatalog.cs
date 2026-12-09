namespace ArchiViewer.Analysis;

/// <summary>Langages d’analyse disponibles.</summary>
public interface ICodeAnalyzerCatalog
{
    /// <summary>Dans l’ordre d’enregistrement.</summary>
    IReadOnlyList<ICodeAnalyzer> Analyzers { get; }

    ICodeAnalyzer? Find(string? id);

    /// <summary>Premier langage qui accepte cette source (extension ou nom du fichier, ou dossier existant).</summary>
    ICodeAnalyzer? FindForSource(string? path);
}

/// <inheritdoc />
public sealed class CodeAnalyzerCatalog(IEnumerable<ICodeAnalyzer> analyzers) : ICodeAnalyzerCatalog
{
    public IReadOnlyList<ICodeAnalyzer> Analyzers { get; } = analyzers.ToArray();

    public ICodeAnalyzer? Find(string? id) => Analyzers.FirstOrDefault(analyzer => analyzer.Id == id);

    public ICodeAnalyzer? FindForSource(string? path) =>
        string.IsNullOrWhiteSpace(path) ? null : Analyzers.FirstOrDefault(analyzer => analyzer.Accepts(path));
}

/// <summary>Règles communes à tous les langages.</summary>
public static class CodeAnalyzerExtensions
{
    /// <summary>
    /// Vrai si la source a la forme attendue : fichier d’un motif reconnu (existant ou non), ou dossier existant.
    /// </summary>
    public static bool Accepts(this ICodeAnalyzer analyzer, string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        if (analyzer.SourceKind == AnalysisSourceKind.Folder)
            return Directory.Exists(path);

        var name = Path.GetFileName(path.TrimEnd('\\', '/'));
        return analyzer.FilePatterns.Any(pattern => pattern.StartsWith('.')
            ? name.EndsWith(pattern, StringComparison.OrdinalIgnoreCase) && name.Length > pattern.Length
            : string.Equals(name, pattern, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Filtre du dialogue d’ouverture : « Solution .sln ou .slnx (*.sln;*.slnx)|*.sln;*.slnx ».</summary>
    public static string FileFilter(this ICodeAnalyzer analyzer)
    {
        var patterns = string.Join(';', analyzer.FilePatterns.Select(pattern => pattern.StartsWith('.') ? "*" + pattern : pattern));
        return $"{analyzer.SourceDescription} ({patterns})|{patterns}";
    }
}
