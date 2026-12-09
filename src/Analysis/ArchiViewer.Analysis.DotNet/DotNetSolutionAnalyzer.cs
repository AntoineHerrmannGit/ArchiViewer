using ArchiViewer.Analysis.DotNet.Diagram;
using ArchiViewer.Analysis.DotNet.Reading;
using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Analysis.DotNet;

/// <summary>Langage « .NET » : une solution .sln ou .slnx devient le diagramme des dépendances de ses projets.</summary>
public sealed class DotNetSolutionAnalyzer(ISolutionAnalyzer analyzer, IDependencyDiagramBuilder builder) : ICodeAnalyzer
{
    public const string AnalyzerId = "dotnet";

    public static readonly ChoiceOption Packages = new("paquets", "Paquets NuGet",
    [
        new AnalysisChoice("tous", "Tous"),
        new AnalysisChoice("sans-systeme", "Sans System.* ni Microsoft.*"),
        new AnalysisChoice("aucun", "Aucun"),
    ], "sans-systeme");

    public static readonly ToggleOption TestProjects = new("tests", "Projets de tests", true);

    public static readonly ToggleOption ExternalProjects = new("externes", "Projets référencés hors de la solution", true);

    /// <summary>Préfixes masqués par le choix « Sans System.* ni Microsoft.* ».</summary>
    public static readonly IReadOnlyList<string> SystemPackagePrefixes = ["System.", "Microsoft."];

    public string Id => AnalyzerId;

    public string Name => ".NET";

    public string SourceDescription => "Solution .NET";

    public AnalysisSourceKind SourceKind => AnalysisSourceKind.File;

    public IReadOnlyList<string> FilePatterns { get; } = [".sln", ".slnx"];

    public IReadOnlyList<AnalysisOption> Options { get; } = [Packages, TestProjects, ExternalProjects];

    public AnalysisResult Analyze(string sourcePath, AnalysisOptionValues options, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        var solution = analyzer.Analyze(sourcePath, cancellation);
        cancellation.ThrowIfCancellationRequested();

        var packages = options.Get(Packages);
        var document = builder.Build(solution, new DependencyDiagramOptions
        {
            IncludePackages = packages != "aucun",
            ExcludedPackagePrefixes = packages == "sans-systeme" ? SystemPackagePrefixes : [],
            IncludeTestProjects = options.Get(TestProjects),
            IncludeExternalProjects = options.Get(ExternalProjects),
        });

        return new AnalysisResult(document, Summarize(document), solution.Warnings);
    }

    /// <summary>« 14 projets, 6 paquets » : les projets sont des rectangles, les paquets des ellipses.</summary>
    public static string Summarize(DiagramDocument document)
    {
        var projects = document.Nodes.Count(node => node.Shape == DiagramShapeKind.Rectangle);
        var packages = document.Nodes.Count(node => node.Shape == DiagramShapeKind.Ellipse);
        return $"{Count(projects, "projet")}, {Count(packages, "paquet")}";
    }

    private static string Count(int count, string noun) => count > 1 ? $"{count} {noun}s" : $"{count} {noun}";
}
