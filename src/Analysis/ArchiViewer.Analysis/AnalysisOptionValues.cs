namespace ArchiViewer.Analysis;

/// <summary>
/// Valeurs des options d’une analyse, par clé. Une valeur absente ou invalide est remplacée par la valeur par
/// défaut de l’option : des valeurs mémorisées par une version antérieure ne gênent jamais.
/// </summary>
public sealed class AnalysisOptionValues
{
    private readonly IReadOnlyDictionary<string, string> _values;

    public AnalysisOptionValues(IReadOnlyDictionary<string, string>? values = null) =>
        _values = values ?? new Dictionary<string, string>();

    public static AnalysisOptionValues Empty { get; } = new();

    /// <summary>Valeurs brutes, telles que mémorisées.</summary>
    public IReadOnlyDictionary<string, string> Values => _values;

    public string Get(AnalysisOption option) =>
        _values.TryGetValue(option.Key, out var value) && option.IsValid(value) ? value : option.DefaultValue;

    public bool Get(ToggleOption option) => Get((AnalysisOption)option) == "true";

    /// <summary>Valeurs complètes et valides pour ces options (les autres clés sont écartées).</summary>
    public static IReadOnlyDictionary<string, string> Normalize(IEnumerable<AnalysisOption> options, AnalysisOptionValues values) =>
        options.ToDictionary(option => option.Key, values.Get);
}
