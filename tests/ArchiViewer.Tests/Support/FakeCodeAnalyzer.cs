using ArchiViewer.Analysis;
using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Tests.Support;

/// <summary>Langage d’analyse factice : résultat, avertissements, erreurs et attente pilotés par le test.</summary>
public sealed class FakeCodeAnalyzer(string id = "faux", string name = "Faux", AnalysisSourceKind kind = AnalysisSourceKind.File, params string[] patterns)
    : ICodeAnalyzer
{
    public static readonly ToggleOption Detail = new("detail", "Détail", true);

    public static readonly ChoiceOption Level = new("niveau", "Niveau",
        [new AnalysisChoice("haut", "Haut"), new AnalysisChoice("bas", "Bas")], "haut");

    public string Id { get; } = id;
    public string Name { get; } = name;
    public string SourceDescription => $"Source {Name}";
    public AnalysisSourceKind SourceKind { get; } = kind;
    public IReadOnlyList<string> FilePatterns { get; } = patterns.Length > 0 ? patterns : [".faux"];
    public IReadOnlyList<AnalysisOption> Options { get; } = [Detail, Level];

    /// <summary>Remplace le résultat par défaut (deux formes reliées).</summary>
    public Func<string, AnalysisOptionValues, CancellationToken, AnalysisResult>? Handler { get; set; }

    public List<(string Path, IReadOnlyDictionary<string, string> Options)> Requests { get; } = [];

    public AnalysisResult Analyze(string sourcePath, AnalysisOptionValues options, CancellationToken cancellation = default)
    {
        lock (Requests)
            Requests.Add((sourcePath, options.Values));
        return Handler?.Invoke(sourcePath, options, cancellation) ?? Result();
    }

    public static AnalysisResult Result(params AnalysisWarning[] warnings)
    {
        var a = new DiagramNode { Title = "A", X = 40, Y = 40 };
        var b = new DiagramNode { Title = "B", X = 40, Y = 300 };
        var document = new DiagramDocument { Title = "Analyse", Nodes = [a, b], Edges = [new DiagramEdge { SourceId = a.Id, TargetId = b.Id }] };
        return new AnalysisResult(document, "2 éléments", warnings);
    }
}
