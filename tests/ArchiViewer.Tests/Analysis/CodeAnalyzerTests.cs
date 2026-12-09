using ArchiViewer.Analysis;
using ArchiViewer.Analysis.DotNet;
using ArchiViewer.Analysis.DotNet.Diagram;
using ArchiViewer.Analysis.DotNet.Model;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Validation;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Analysis;

/// <summary>Contrat commun des langages d’analyse et langage « .NET ».</summary>
public sealed class CodeAnalyzerTests
{
    private static ICodeAnalyzerCatalog Catalog() =>
        new ServiceCollection().AddArchiViewerDotNetAnalysis().BuildServiceProvider().GetRequiredService<ICodeAnalyzerCatalog>();

    private static string RepositorySolution => Path.Combine(SolutionWorkspace.RepositoryRoot, "AchiViewer.slnx");

    [Fact]
    public void Catalogue_SansLangage_EstVide() =>
        Assert.Empty(new ServiceCollection().AddArchiViewerAnalysis().BuildServiceProvider().GetRequiredService<ICodeAnalyzerCatalog>().Analyzers);

    [Theory]
    [InlineData(@"C:\Depot\Exemple.sln", "dotnet")]
    [InlineData(@"C:\Depot\Exemple.SLNX", "dotnet")]
    [InlineData(@"C:\Depot\Exemple.csproj", null)]
    [InlineData(@"C:\Depot\.sln", null)]
    [InlineData("", null)]
    public void Catalogue_LangageDeduitDeLaSource(string path, string? expected)
    {
        var catalog = Catalog();
        Assert.Equal(expected, catalog.FindForSource(path)?.Id);
        Assert.Same(catalog.Analyzers.Single(), catalog.Find("dotnet"));
        Assert.Null(catalog.Find("python"));
    }

    [Fact]
    public void FiltreDuDialogue_ConstruitDepuisLesMotifs() =>
        Assert.Equal("Solution .NET (*.sln;*.slnx)|*.sln;*.slnx", Catalog().Analyzers[0].FileFilter());

    [Fact]
    public void ValeursDesOptions_AbsentesOuInvalides_RemplaceesParLeDefaut()
    {
        var values = new AnalysisOptionValues(new Dictionary<string, string>
        {
            ["paquets"] = "inconnu",
            ["tests"] = "false",
            ["externes"] = "oui",
            ["obsolete"] = "x",
        });

        Assert.Equal("sans-systeme", values.Get(DotNetSolutionAnalyzer.Packages));
        Assert.False(values.Get(DotNetSolutionAnalyzer.TestProjects));
        Assert.True(values.Get(DotNetSolutionAnalyzer.ExternalProjects));
        Assert.Equal(
            new Dictionary<string, string> { ["paquets"] = "sans-systeme", ["tests"] = "false", ["externes"] = "true" },
            AnalysisOptionValues.Normalize(Catalog().Analyzers[0].Options, values));
    }

    [Fact]
    public void DotNet_OptionsParDefaut_SansPaquetsSystemeNiMicrosoft()
    {
        var result = Catalog().Analyzers[0].Analyze(RepositorySolution, AnalysisOptionValues.Empty);

        new DiagramValidator().Validate(result.Document);
        DiagramAssert.NoOverlap(result.Document);
        Assert.Equal("AchiViewer", result.Document.Title);
        Assert.Equal("15 projets, 3 paquets", result.Summary);
        Assert.Empty(result.Warnings);
        Assert.DoesNotContain(result.Document.Nodes, node => node.Title.StartsWith("Microsoft.", StringComparison.Ordinal));
        Assert.True(Y(result.Document, "ArchiViewer.App") < Y(result.Document, "ArchiViewer.Presentation"));
        Assert.True(Y(result.Document, "ArchiViewer.Presentation") < Y(result.Document, "ArchiViewer.Domain"));
    }

    [Theory]
    [InlineData("tous", "true", "15 projets, 6 paquets")]
    [InlineData("aucun", "true", "15 projets, 0 paquet")]
    [InlineData("aucun", "false", "14 projets, 0 paquet")]
    public void DotNet_OptionsAppliquees(string packages, string tests, string summary)
    {
        var options = new AnalysisOptionValues(new Dictionary<string, string> { ["paquets"] = packages, ["tests"] = tests });
        Assert.Equal(summary, Catalog().Analyzers[0].Analyze(RepositorySolution, options).Summary);
    }

    [Fact]
    public void DotNet_BilanAuSingulier()
    {
        var project = new ProjectModel("A", @"C:\Depot\A\A.csproj", null, true, true, "Microsoft.NET.Sdk", ["net10.0"], false, [],
            [new PackageReferenceModel("Serilog", "4.0.0"), new PackageReferenceModel("serilog", "4.0.0")]);
        var solution = new SolutionModel("S", @"C:\Depot\S.slnx", [project], []);
        Assert.Equal("1 projet, 1 paquet", DotNetSolutionAnalyzer.Summarize(solution, DependencyDiagramOptions.Default));
    }

    private static double Y(DiagramDocument document, string name) =>
        document.Nodes.Single(node => node.Title.Split('\n')[0] == name).Y;
}
