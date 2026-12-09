using System.Globalization;
using ArchiViewer.Analysis.DotNet.Diagram;
using ArchiViewer.Analysis.DotNet.Reading;
using ArchiViewer.Analysis.DotNet.Model;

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

    public static readonly ToggleOption TargetFrameworks = new("frameworks", "Frameworks cibles sous le nom des projets", true);

    public static readonly ToggleOption SolutionFolderGroups = new("groupes", "Grouper les projets par dossier de solution", true);

    public static readonly ToggleOption SolutionFolderColors = new("couleurs", "Colorier les projets par dossier de solution", true);

    public static readonly ChoiceOption RowWidth = new("rangee", "Formes par rangée, au plus",
    [
        new AnalysisChoice("4", "4"),
        new AnalysisChoice("6", "6"),
        new AnalysisChoice("8", "8"),
        new AnalysisChoice("12", "12"),
    ], "8");

    /// <summary>Préfixes masqués par le choix « Sans System.* ni Microsoft.* ».</summary>
    public static readonly IReadOnlyList<string> SystemPackagePrefixes = ["System.", "Microsoft."];

    public string Id => AnalyzerId;

    public string Name => ".NET";

    public string SourceDescription => "Solution .NET";

    public AnalysisSourceKind SourceKind => AnalysisSourceKind.File;

    public IReadOnlyList<string> FilePatterns { get; } = [".sln", ".slnx"];

    public IReadOnlyList<AnalysisOption> Options { get; } =
        [Packages, TestProjects, ExternalProjects, TargetFrameworks, SolutionFolderGroups, SolutionFolderColors, RowWidth];

    public AnalysisResult Analyze(string sourcePath, AnalysisOptionValues options, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        var solution = analyzer.Analyze(sourcePath, cancellation);
        cancellation.ThrowIfCancellationRequested();

        var packages = options.Get(Packages);
        var diagramOptions = new DependencyDiagramOptions
        {
            IncludePackages = packages != "aucun",
            ExcludedPackagePrefixes = packages == "sans-systeme" ? SystemPackagePrefixes : [],
            IncludeTestProjects = options.Get(TestProjects),
            IncludeExternalProjects = options.Get(ExternalProjects),
            ShowTargetFrameworks = options.Get(TargetFrameworks),
            GroupBySolutionFolder = options.Get(SolutionFolderGroups),
            ColorBySolutionFolder = options.Get(SolutionFolderColors),
            MaximumNodesPerRow = int.Parse(options.Get(RowWidth), CultureInfo.InvariantCulture),
        };

        return new AnalysisResult(builder.Build(solution, diagramOptions), Summarize(solution, diagramOptions), solution.Warnings);
    }

    /// <summary>« 14 projets, 6 paquets » : projets affichés, et paquets distincts listés dans leurs formes.</summary>
    public static string Summarize(SolutionModel solution, DependencyDiagramOptions options)
    {
        ArgumentNullException.ThrowIfNull(solution);
        ArgumentNullException.ThrowIfNull(options);
        var projects = solution.Projects.Where(options.IsProjectShown).ToList();
        var packages = projects
            .SelectMany(project => project.PackageReferences)
            .Select(package => package.Id)
            .Where(options.IsPackageShown)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();
        return $"{Count(projects.Count, "projet")}, {Count(packages, "paquet")}";
    }

    private static string Count(int count, string noun) 
        => count > 1 ? $"{count} {noun}s" : $"{count} {noun}";
}
