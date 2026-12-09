using ArchiViewer.Analysis.DotNet;
using ArchiViewer.Analysis.DotNet.Diagram;
using ArchiViewer.Analysis.DotNet.Model;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Persistence.Validation;
using ArchiViewer.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Analysis;

public sealed class DependencyDiagramBuilderTests
{
    private const string Root = @"C:\Depot";
    private static readonly DependencyDiagramBuilder Builder = new();

    private static string PathOf(string name) => Path.Combine(Root, name, name + ".csproj");

    private static ProjectModel Project(
        string name, string[]? references = null, PackageReferenceModel[]? packages = null,
        string? folder = null, bool test = false, bool inSolution = true, bool loaded = true) =>
        new(name, PathOf(name), folder, inSolution, loaded, "Microsoft.NET.Sdk", loaded ? ["net10.0"] : [], test,
            (references ?? []).Select(PathOf).ToList(), packages ?? []);

    private static SolutionModel Solution(params ProjectModel[] projects) =>
        new("Exemple", Path.Combine(Root, "Exemple.slnx"), projects, []);

    private static PackageReferenceModel Package(string id, string? version = "1.0.0") => new(id, version);

    /// <summary>Appli → Services → Domaine ; Appli → Domaine ; Essais → Services ; paquets.</summary>
    private static SolutionModel Layered() => Solution(
        Project("Appli", ["Services", "Domaine"], [Package("Serilog", "4.0.0")], folder: "Applis"),
        Project("Services", ["Domaine"], [Package("Serilog", "4.0.0"), Package("Dapper", "2.1.35")], folder: "Coeur"),
        Project("Domaine", folder: "Coeur"),
        Project("Essais", ["Services"], [Package("xunit", "2.9.3")], folder: "Tests", test: true));

    private static DiagramNode Node(DiagramDocument document, string name) =>
        Assert.Single(document.Nodes, node => node.Title.Split('\n')[0] == name);

    [Fact]
    public void Diagramme_ValideEtEnregistrable()
    {
        var document = Builder.Build(Layered());

        new DiagramValidator().Validate(document);
        var json = TestServices.Serializer.Serialize(document);
        Assert.Equal(json, TestServices.Serializer.Serialize(TestServices.Serializer.Deserialize(json)));
        Assert.Equal("Exemple", document.Title);
        Assert.Equal(7, document.Nodes.Count);
        Assert.Equal(8, document.Edges.Count);
    }

    [Fact]
    public void Couches_ChaqueProjetAuDessusDeSesDependances_PaquetsEnBas()
    {
        var document = Builder.Build(Layered());
        var byId = document.Nodes.ToDictionary(node => node.Id);

        Assert.All(document.Edges, edge => Assert.True(byId[edge.SourceId].Y + byId[edge.SourceId].Height < byId[edge.TargetId].Y));
        Assert.Equal(Node(document, "Appli").Y, Node(document, "Essais").Y);
        var lowestProject = document.Nodes.Where(node => node.Shape == DiagramShapeKind.Rectangle).Max(node => node.Y);
        Assert.All(document.Nodes.Where(node => node.Shape == DiagramShapeKind.Ellipse), package => Assert.True(package.Y > lowestProject));
    }

    [Fact]
    public void FormesEtLiens_StyleSelonLaNature()
    {
        var document = Builder.Build(Solution(
            Project("Appli", ["Externe", "Absent"], [Package("Serilog", "4.0.0")]),
            Project("Externe", inSolution: false),
            Project("Absent", loaded: false),
            Project("Essais", ["Appli"], test: true)));

        Assert.Equal("Appli\nnet10.0", Node(document, "Appli").Title);
        Assert.Equal("Serilog\n4.0.0", Node(document, "Serilog").Title);
        Assert.Equal("Absent\n(introuvable)", Node(document, "Absent").Title);
        Assert.Equal(
            [("Appli", DiagramShapeKind.Rectangle, ColorEnum.Blue500, LineStyle.Solid),
             ("Externe", DiagramShapeKind.Rectangle, ColorEnum.Graphite500, LineStyle.Dashed),
             ("Absent", DiagramShapeKind.Rectangle, ColorEnum.Red500, LineStyle.Dashed),
             ("Essais", DiagramShapeKind.Rectangle, ColorEnum.Sage500, LineStyle.Solid),
             ("Serilog", DiagramShapeKind.Ellipse, ColorEnum.Amber500, LineStyle.Solid)],
            document.Nodes.Select(node => (node.Title.Split('\n')[0], node.Shape, node.BorderColor, node.BorderStyle)));
        Assert.All(document.Nodes, node => Assert.Equal(DiagramTextAlignment.Center, node.TextAlignment));

        var package = Assert.Single(document.Edges, edge => edge.TargetId == Node(document, "Serilog").Id);
        Assert.Equal((LineStyle.Dashed, ColorEnum.Amber500, EdgeDirection.Forward), (package.StrokeStyle, package.StrokeColor, package.Direction));
        Assert.Equal(string.Empty, package.Label);
    }

    [Fact]
    public void VersionsDifferentes_IndiqueesSurLesLiens()
    {
        var document = Builder.Build(Solution(
            Project("A", packages: [Package("Serilog", "3.1.0")]),
            Project("B", packages: [Package("Serilog", "4.0.0")]),
            Project("C", packages: [Package("Serilog", null)])));

        Assert.Equal("Serilog", Node(document, "Serilog").Title);
        Assert.Equal(["3.1.0", "4.0.0", "?"], document.Edges.Select(edge => edge.Label));
    }

    [Fact]
    public void Groupes_UnParDossierDeSolutionAyantAuMoinsDeuxProjets()
    {
        var document = Builder.Build(Layered());

        Assert.NotNull(Node(document, "Services").GroupId);
        Assert.Equal(Node(document, "Services").GroupId, Node(document, "Domaine").GroupId);
        Assert.Null(Node(document, "Appli").GroupId);
        Assert.Null(Node(document, "Essais").GroupId);
        Assert.All(document.Nodes.Where(node => node.Shape == DiagramShapeKind.Ellipse), node => Assert.Null(node.GroupId));

        var ungrouped = Builder.Build(Layered(), new DependencyDiagramOptions { GroupBySolutionFolder = false });
        Assert.All(ungrouped.Nodes, node => Assert.Null(node.GroupId));
    }

    [Fact]
    public void Filtres_PaquetsPrefixesTestsEtProjetsExternes()
    {
        var solution = Solution(
            Project("Appli", ["Externe"], [Package("System.Text.Json"), Package("Serilog")]),
            Project("Externe", inSolution: false),
            Project("Essais", ["Appli"], [Package("xunit")], test: true));
        string[] Titles(DependencyDiagramOptions options) =>
            Builder.Build(solution, options).Nodes.Select(node => node.Title.Split('\n')[0]).ToArray();

        Assert.Equal(["Appli", "Externe", "Essais", "Serilog", "System.Text.Json", "xunit"], Titles(DependencyDiagramOptions.Default));
        Assert.Equal(["Appli", "Externe", "Essais"], Titles(new DependencyDiagramOptions { IncludePackages = false }));
        Assert.Equal(["Appli", "Externe", "Essais", "Serilog", "xunit"], Titles(new DependencyDiagramOptions { ExcludedPackagePrefixes = ["system."] }));
        Assert.Equal(["Appli", "Externe", "Serilog", "System.Text.Json"], Titles(new DependencyDiagramOptions { IncludeTestProjects = false }));
        Assert.Equal(["Appli", "Essais", "Serilog", "System.Text.Json", "xunit"], Titles(new DependencyDiagramOptions { IncludeExternalProjects = false }));
        Assert.Equal("Appli", Builder.Build(solution, new DependencyDiagramOptions { ShowTargetFrameworks = false }).Nodes[0].Title);
    }

    [Fact]
    public void Resultat_Deterministe()
    {
        var first = TestServices.Serializer.Serialize(Builder.Build(Layered()));
        var second = TestServices.Serializer.Serialize(Builder.Build(Layered()));
        Assert.Equal(first, second);
    }

    [Fact]
    public void ReferenceCirculaire_NeBloquePas()
    {
        var document = Builder.Build(Solution(Project("A", ["B"]), Project("B", ["C"]), Project("C", ["A"])));
        new DiagramValidator().Validate(document);
        Assert.Equal(3, document.Edges.Count);
    }

    [Fact]
    public void CoucheLarge_RepartieSurPlusieursRangeesSansChevauchement()
    {
        var packages = Enumerable.Range(1, 5).Select(index => Package($"Paquet{index}")).ToArray();
        var document = Builder.Build(Solution(Project("Appli", packages: packages)), new DependencyDiagramOptions { MaximumNodesPerRow = 2 });

        var rows = document.Nodes.Where(node => node.Shape == DiagramShapeKind.Ellipse).GroupBy(node => node.Y).ToList();
        Assert.Equal([2, 2, 1], rows.Select(row => row.Count()));
        AssertNoOverlap(document);
    }

    [Fact]
    public void SolutionDuDepot_DiagrammeValideSansChevauchement()
    {
        var generator = new ServiceCollection().AddArchiViewerDotNetAnalysis().BuildServiceProvider()
            .GetRequiredService<ISolutionDiagramGenerator>();

        var result = generator.Generate(Path.Combine(SolutionWorkspace.RepositoryRoot, "AchiViewer.slnx"));

        new DiagramValidator().Validate(result.Document);
        AssertNoOverlap(result.Document);
        Assert.Equal("AchiViewer", result.Document.Title);
        Assert.True(Node(result.Document, "ArchiViewer.App").Y < Node(result.Document, "ArchiViewer.Presentation").Y);
        Assert.True(Node(result.Document, "ArchiViewer.Presentation").Y < Node(result.Document, "ArchiViewer.Domain").Y);
        Assert.Equal("CommunityToolkit.Mvvm\n8.4.0", Node(result.Document, "CommunityToolkit.Mvvm").Title);
    }

    private static void AssertNoOverlap(DiagramDocument document)
    {
        var nodes = document.Nodes;
        for (var i = 0; i < nodes.Count; i++)
        {
            for (var j = i + 1; j < nodes.Count; j++)
            {
                var (a, b) = (nodes[i], nodes[j]);
                var overlap = a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
                Assert.False(overlap, $"{a.Title} chevauche {b.Title}");
            }
        }
    }
}
