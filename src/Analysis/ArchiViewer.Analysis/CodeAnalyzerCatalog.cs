namespace ArchiViewer.Analysis;

/// <inheritdoc />
public sealed class CodeAnalyzerCatalog(IEnumerable<ICodeAnalyzer> analyzers) : ICodeAnalyzerCatalog
{
    public IReadOnlyList<ICodeAnalyzer> Analyzers { get; } = analyzers.ToArray();

    public ICodeAnalyzer? Find(string? id) => Analyzers.FirstOrDefault(analyzer => analyzer.Id == id);

    public ICodeAnalyzer? FindForSource(string? path) =>
        string.IsNullOrWhiteSpace(path) ? null : Analyzers.FirstOrDefault(analyzer => analyzer.Accepts(path));
}
