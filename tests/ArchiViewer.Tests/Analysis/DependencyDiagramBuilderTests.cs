using ArchiViewer.Analysis.DotNet.Diagram;
using ArchiViewer.Analysis.DotNet.Model;
using ArchiViewer.Analysis.Text;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Persistence.Validation;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Analysis;

public sealed class DependencyDiagramBuilderTests
{
    private const string Root = @"C:\Depot";
    private static readonly DependencyDiagramBuilder Builder = new(EstimatedAnalysisTextMeasurer.Instance);

    private static string PathOf(string name) => Path.Combine(Root, name, name + ".csproj");

    private static ProjectModel Project(
        string name, string[]? references = null, PackageReferenceModel[]? packages = null,
        string? folder = null, bool test = false, bool inSolution = true, bool loaded = true) =>
        new(name, PathOf(name), folder, inSolution, loaded, "Microsoft.NET.Sdk", loaded ? ["net10.0"] : [], test,
            (references ?? []).Select(PathOf).ToList(), packages ?? []);

    private static SolutionModel Solution(params ProjectModel[] projects) =>
        new("Exemple", Path.Combine(Root, "Exemple.slnx"), projects, []);

    private static PackageReferenceModel Package(string id, string? version = "1.0.0") => new(id, version);

    /// <summary>Appli → Services → Domaine ; Appli → Domaine ; Essais → Services ; paquets déclarés par trois projets.</summary>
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
        Assert.Equal(4, document.Nodes.Count);
        Assert.Equal(4, document.Edges.Count);
    }

    [Fact]
    public void Couches_ChaqueProjetAuDessusDeSesDependances()
    {
        var document = Builder.Build(Layered());
        var byId = document.Nodes.ToDictionary(node => node.Id);

        Assert.All(document.Edges, edge => Assert.True(byId[edge.SourceId].Y + byId[edge.SourceId].Height < byId[edge.TargetId].Y));
        Assert.Equal(Node(document, "Appli").Y, Node(document, "Essais").Y);
        DiagramAssert.NoOverlap(document);
    }

    [Fact]
    public void Paquets_ListesDansLaFormeDuProjetQuiLesDeclare()
    {
        var document = Builder.Build(Layered());

        var services = Node(document, "Services");
        Assert.Equal((DiagramShapeKind.Note, "Services\nnet10.0", "Dapper 2.1.35\nSerilog 4.0.0", true),
            (services.Shape, services.Title, services.Body, services.ShowBodySeparator));
        Assert.Equal("Serilog 4.0.0", Node(document, "Appli").Body);
        var domain = Node(document, "Domaine");
        Assert.Equal((DiagramShapeKind.Rectangle, string.Empty, false), (domain.Shape, domain.Body, domain.ShowBodySeparator));
        Assert.DoesNotContain(document.Nodes, node => node.Title.StartsWith("Serilog", StringComparison.Ordinal));
        Assert.True(services.Height > domain.Height);
    }

    [Fact]
    public void Paquets_SansVersionEtEnDouble()
    {
        var document = Builder.Build(Solution(
            Project("A", packages: [Package("Serilog", null), Package("Dapper", "2.1.35"), Package("dapper", "2.1.35")])));

        Assert.Equal("Dapper 2.1.35\nSerilog", Assert.Single(document.Nodes).Body);
    }

    [Fact]
    public void FormesEtLiens_StyleSelonLaNature()
    {
        var document = Builder.Build(Solution(
            Project("Appli", ["Externe", "Absent"], [Package("Serilog", "4.0.0")]),
            Project("Externe", inSolution: false),
            Project("Absent", loaded: false),
            Project("Essais", ["Appli"], test: true)),
            new DependencyDiagramOptions { ColorBySolutionFolder = false });

        Assert.Equal("Appli\nnet10.0", Node(document, "Appli").Title);
        Assert.Equal("Absent\n(introuvable)", Node(document, "Absent").Title);
        Assert.Equal(
            [("Appli", DiagramShapeKind.Note, ColorEnum.Blue500, LineStyle.Solid),
             ("Externe", DiagramShapeKind.Rectangle, ColorEnum.Graphite500, LineStyle.Dashed),
             ("Absent", DiagramShapeKind.Rectangle, ColorEnum.Red500, LineStyle.Dashed),
             ("Essais", DiagramShapeKind.Rectangle, ColorEnum.Sage500, LineStyle.Solid)],
            document.Nodes.Select(node => (node.Title.Split('\n')[0], node.Shape, node.BorderColor, node.BorderStyle)));
        Assert.All(document.Nodes, node => Assert.Equal((DiagramTextAlignment.Center, ColorEnum.Graphite500), (node.TextAlignment, node.TextColor)));
        Assert.All(document.Edges, edge => Assert.Equal(
            (EdgeRouting.Manhattan, LineStyle.Solid, ColorEnum.Blue500, EdgeDirection.Forward, string.Empty),
            (edge.Routing, edge.StrokeStyle, edge.StrokeColor, edge.Direction, edge.Label)));
    }

    [Fact]
    public void Groupes_UnParDossierDeSolutionAyantAuMoinsDeuxProjets()
    {
        var document = Builder.Build(Layered());

        Assert.NotNull(Node(document, "Services").GroupId);
        Assert.Equal(Node(document, "Services").GroupId, Node(document, "Domaine").GroupId);
        Assert.Null(Node(document, "Appli").GroupId);
        Assert.Null(Node(document, "Essais").GroupId);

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
        string[] Contents(DependencyDiagramOptions options) =>
            Builder.Build(solution, options).Nodes.Select(node => node.Title.Split('\n')[0] + " : " + node.Body.Replace('\n', ',')).ToArray();

        Assert.Equal(["Appli : Serilog 1.0.0,System.Text.Json 1.0.0", "Externe : ", "Essais : xunit 1.0.0"], Contents(DependencyDiagramOptions.Default));
        Assert.Equal(["Appli : ", "Externe : ", "Essais : "], Contents(new DependencyDiagramOptions { IncludePackages = false }));
        Assert.Equal(["Appli : Serilog 1.0.0", "Externe : ", "Essais : xunit 1.0.0"], Contents(new DependencyDiagramOptions { ExcludedPackagePrefixes = ["system."] }));
        Assert.Equal(["Appli : Serilog 1.0.0,System.Text.Json 1.0.0", "Externe : "], Contents(new DependencyDiagramOptions { IncludeTestProjects = false }));
        Assert.Equal(["Appli : Serilog 1.0.0,System.Text.Json 1.0.0", "Essais : xunit 1.0.0"], Contents(new DependencyDiagramOptions { IncludeExternalProjects = false }));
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
    public void ReferenceCirculaire_AnalyseRefuseeAvecLeCycle()
    {
        var error = Assert.Throws<InvalidDataException>(() =>
            Builder.Build(Solution(Project("A", ["B"]), Project("B", ["C"]), Project("C", ["A"]))));
        Assert.Equal("la solution contient une dépendance circulaire entre projets (A → B → C → A)", error.Message);
    }

    [Fact]
    public void Diagramme_DeNatureDependances()
    {
        var document = Builder.Build(Solution(Project("A", ["B"]), Project("B")));
        Assert.Equal(DiagramKind.Dependencies, document.Kind);
        new DiagramValidator().Validate(document);
    }

    [Fact]
    public void Couleurs_FamilleParDossierEtNuanceParProfondeur()
    {
        var document = Builder.Build(Solution(
            Project("Racine"),
            Project("Appli", folder: "GUI"),
            Project("Noyau", folder: "Core"),
            Project("Outils", folder: "Core/Outils"),
            Project("Xml", folder: "core/outils/Xml"),
            Project("Profond", folder: "Core/A/B/C/D/E"),
            Project("Essais", folder: "Tests", test: true),
            Project("Externe", folder: "Core", inSolution: false),
            Project("Absent", folder: "Core", loaded: false)));

        // Dossiers de premier niveau par ordre alphabétique : Core → Teal, GUI → Rose, Tests → Amber.
        Assert.Equal(
            [("Racine", ColorEnum.Blue100, ColorEnum.Blue500),
             ("Appli", ColorEnum.Rose100, ColorEnum.Rose300),
             ("Noyau", ColorEnum.Teal100, ColorEnum.Teal300),
             ("Outils", ColorEnum.Teal100, ColorEnum.Teal400),
             ("Xml", ColorEnum.Teal200, ColorEnum.Teal400),
             ("Profond", ColorEnum.Teal300, ColorEnum.Teal500),
             ("Essais", ColorEnum.Amber100, ColorEnum.Amber300),
             ("Externe", ColorEnum.Graphite100, ColorEnum.Graphite500),
             ("Absent", ColorEnum.Red100, ColorEnum.Red500)],
            document.Nodes.Select(node => (node.Title.Split('\n')[0], node.FillColor, node.BorderColor)));
        new DiagramValidator().Validate(document);
    }

    [Fact]
    public void Couleurs_StablesQuandDesProjetsSontMasques()
    {
        var solution = Solution(Project("Essais", folder: "Aaa", test: true), Project("Appli", folder: "Zzz"));
        var hidden = Builder.Build(solution, new DependencyDiagramOptions { IncludeTestProjects = false });
        Assert.Equal(ColorEnum.Rose100, Node(hidden, "Appli").FillColor);
    }

    [Fact]
    public void Couleurs_FamillesContiguesDansLaPalette()
    {
        foreach (var family in SolutionFolderPalette.Families)
        {
            var name = family.ToString()[..^3];
            Assert.Equal(
                Enumerable.Range(1, 5).Select(shade => $"{name}{shade}00"),
                Enumerable.Range(0, 5).Select(offset => ((ColorEnum)((int)family + offset)).ToString()));
        }
        Assert.DoesNotContain(SolutionFolderPalette.Families, family => family is ColorEnum.Blue100 or ColorEnum.Red100 or ColorEnum.Graphite100);
    }

    [Fact]
    public void CoucheLarge_RepartieSurPlusieursRangeesSansChevauchement()
    {
        var libraries = Enumerable.Range(1, 5).Select(index => Project($"Bibliotheque{index}", packages: [Package("Serilog")])).ToArray();
        var document = Builder.Build(Solution(libraries), new DependencyDiagramOptions { MaximumNodesPerRow = 2 });

        var rows = document.Nodes.GroupBy(node => node.Y).ToList();
        Assert.Equal([2, 2, 1], rows.Select(row => row.Count()));
        DiagramAssert.NoOverlap(document);
    }

    [Fact]
    public void Tailles_SuiventLaMesureDuTexte()
    {
        // Mesure factice : titre 12 px par caractère et 20 px par ligne, paquets 4 px et 15 px.
        var builder = new DependencyDiagramBuilder(new FakeAnalysisTextMeasurer());
        var document = builder.Build(Solution(
            Project("ProjetAuNomTresLong", ["Domaine"], [Package("A"), Package("B")]),
            Project("Domaine")));

        // Note : largeur 19 × 12 + 36 = 264 → 270 ; hauteur 10 + 2 × 20 + 13 + 2 × 15 + 10 = 103 → 110.
        var note = Node(document, "ProjetAuNomTresLong");
        Assert.Equal((270, 110), (note.Width, note.Height));
        // Rectangle : largeur minimale 160 ; hauteur 2 × 20 + 36 = 76 → 80.
        var rectangle = Node(document, "Domaine");
        Assert.Equal((160, 80), (rectangle.Width, rectangle.Height));
        // L’estimation par défaut (9 px par caractère de titre) aurait donné une autre largeur.
        Assert.Equal(210, Node(Builder.Build(Solution(
            Project("ProjetAuNomTresLong", ["Domaine"], [Package("A"), Package("B")]),
            Project("Domaine"))), "ProjetAuNomTresLong").Width);
    }
}
