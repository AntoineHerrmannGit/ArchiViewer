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

    private static string RepositorySolution => Path.Combine(SolutionWorkspace.RepositoryRoot, "ArchiViewer.slnx");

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
            new Dictionary<string, string>
            {
                ["paquets"] = "sans-systeme", ["tests"] = "false", ["externes"] = "true",
                ["frameworks"] = "true", ["groupes"] = "true", ["couleurs"] = "true", ["rangee"] = "8",
            },
            AnalysisOptionValues.Normalize(Catalog().Analyzers[0].Options, values));
    }

    /// <summary>
    /// Chaque réglage du diagramme est proposé dans le dialogue : une propriété ajoutée à DependencyDiagramOptions
    /// sans option correspondante fait échouer ce test.
    /// </summary>
    [Fact]
    public void DotNet_ToutReglageDuDiagrammeEstUneOptionDuDialogue()
    {
        var settable = typeof(DependencyDiagramOptions).GetProperties()
            .Where(property => property.SetMethod is not null)
            .Select(property => property.Name)
            .Order();
        var exposed = new Dictionary<string, string>
        {
            [nameof(DependencyDiagramOptions.IncludePackages)] = "paquets",
            [nameof(DependencyDiagramOptions.ExcludedPackagePrefixes)] = "paquets",
            [nameof(DependencyDiagramOptions.IncludeTestProjects)] = "tests",
            [nameof(DependencyDiagramOptions.IncludeExternalProjects)] = "externes",
            [nameof(DependencyDiagramOptions.ShowTargetFrameworks)] = "frameworks",
            [nameof(DependencyDiagramOptions.GroupBySolutionFolder)] = "groupes",
            [nameof(DependencyDiagramOptions.ColorBySolutionFolder)] = "couleurs",
            [nameof(DependencyDiagramOptions.MaximumNodesPerRow)] = "rangee",
        };

        Assert.Equal(settable, exposed.Keys.Order());
        Assert.Equal(exposed.Values.Distinct().Order(), Catalog().Analyzers[0].Options.Select(option => option.Key).Order());
        Assert.Equal(
            ["Paquets NuGet", "Projets de tests", "Projets référencés hors de la solution",
             "Frameworks cibles sous le nom des projets", "Grouper les projets par dossier de solution",
             "Colorier les projets par dossier de solution", "Formes par rangée, au plus"],
            Catalog().Analyzers[0].Options.Select(option => option.Label));
    }

    [Fact]
    public void DotNet_FrameworksGroupesEtLargeurDesRangees()
    {
        var analyzer = Catalog().Analyzers[0];
        DiagramDocument Analyze(Dictionary<string, string> values) =>
            analyzer.Analyze(RepositorySolution, new AnalysisOptionValues(values)).Document;

        var standard = Analyze([]);
        Assert.Contains(standard.Nodes, node => node.GroupId is not null);
        Assert.All(standard.Nodes, node => Assert.Contains("\nnet", node.Title));
        Assert.Contains(standard.Nodes.GroupBy(node => node.Y), row => row.Count() > 4);

        var custom = Analyze(new() { ["frameworks"] = "false", ["groupes"] = "false", ["rangee"] = "4" });
        Assert.All(custom.Nodes, node => Assert.Null(node.GroupId));
        Assert.All(custom.Nodes, node => Assert.DoesNotContain('\n', node.Title));
        Assert.All(custom.Nodes.GroupBy(node => node.Y), row => Assert.True(row.Count() <= 4));
        DiagramAssert.NoOverlap(custom);
    }

    [Fact]
    public void DotNet_OptionsParDefaut_SansPaquetsSystemeNiMicrosoft()
    {
        var result = Catalog().Analyzers[0].Analyze(RepositorySolution, AnalysisOptionValues.Empty);

        new DiagramValidator().Validate(result.Document);
        DiagramAssert.NoOverlap(result.Document);
        Assert.Equal("ArchiViewer", result.Document.Title);
        Assert.Equal("17 projets, 3 paquets", result.Summary);
        Assert.Empty(result.Warnings);
        Assert.DoesNotContain(result.Document.Nodes, node => node.Title.StartsWith("Microsoft.", StringComparison.Ordinal));
        Assert.True(Y(result.Document, "ArchiViewer.App") < Y(result.Document, "ArchiViewer.Presentation"));
        Assert.True(Y(result.Document, "ArchiViewer.Presentation") < Y(result.Document, "ArchiViewer.Domain"));
    }

    [Theory]
    [InlineData("tous", "true", "17 projets, 6 paquets")]
    [InlineData("aucun", "true", "17 projets, 0 paquet")]
    [InlineData("aucun", "false", "16 projets, 0 paquet")]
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
