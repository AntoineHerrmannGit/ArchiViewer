namespace ArchiViewer.Analysis;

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
