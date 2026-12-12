using ArchiViewer.Analysis;
using ArchiViewer.Analysis.DotNet;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout;
using ArchiViewer.Layout.Layered;
using ArchiViewer.Layout.Layered.Evaluation;
using ArchiViewer.Tests.Analysis;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace ArchiViewer.Tests.Layout;

/// <summary>Moteur « arbre de dépendances » : étages, chevauchements, liens hors des formes, croisements.</summary>
public sealed class LayeredLayoutEngineTests(ITestOutputHelper output)
{
    private static readonly IEdgeShapeBuilder EdgeShapes = new EdgeShapeBuilder(EdgeRouterCatalog.CreateDefault());
    private static readonly LayeredLayoutEngine Engine = new(EdgeShapes, new LayeredLayoutOptions());

    private static DiagramNode Project(string name, double x = 0, double y = 0, double width = 160) =>
        new() { Title = name, X = x, Y = y, Width = width, Height = 60 };

    private static DiagramEdge DependsOn(DiagramNode project, DiagramNode dependency) =>
        new() { SourceId = project.Id, TargetId = dependency.Id, Routing = EdgeRouting.Manhattan };

    private static DiagramDocument Dependencies(IEnumerable<DiagramNode> nodes, IEnumerable<DiagramEdge> edges) =>
        new() { Kind = DiagramKind.Dependencies, Nodes = nodes.ToList(), Edges = edges.ToList() };

    /// <summary>Applique le résultat comme l’éditeur et vérifie les règles : étages, formes et liens.</summary>
    private static DiagramDocument ApplyAndCheck(DiagramDocument document, LayoutResult result)
    {
        result.EnsureValidFor(document);
        var arranged = LayeredLayoutEngine.Arrange(document, result.NodePositions, result.EdgeRoutes!);
        var nodes = arranged.Nodes.ToDictionary(node => node.Id);

        // Chaque projet est au-dessus de ses dépendances, juste au-dessus de la plus haute.
        var floorTops = arranged.Nodes.Select(node => node.Y).Distinct().Order().ToList();
        foreach (var node in arranged.Nodes)
        {
            var dependencies = arranged.Edges.Where(edge => edge.SourceId == node.Id).Select(edge => nodes[edge.TargetId]).ToList();
            Assert.All(dependencies, dependency => Assert.True(node.Y + node.Height < dependency.Y));
            var expected = dependencies.Count == 0 ? floorTops.Count - 1 : dependencies.Min(dependency => floorTops.IndexOf(dependency.Y)) - 1;
            Assert.Equal(expected, floorTops.IndexOf(node.Y));
        }

        // Tracés Manhattan orthogonaux, raccords compris : celui de l’arbre (1 ou 2 points), ou l’automatique (aucun).
        foreach (var edge in arranged.Edges)
        {
            var points = EdgeShapes.Build(edge, nodes[edge.SourceId], nodes[edge.TargetId]).Figure.GetControlPolygon().ToArray();
            Assert.Equal(EdgeRouting.Manhattan, edge.Routing);
            Assert.InRange(edge.Waypoints.Count, 0, 2);
            for (var index = 1; index < points.Length; index++)
                Assert.True(Math.Abs(points[index].X - points[index - 1].X) < 0.01 || Math.Abs(points[index].Y - points[index - 1].Y) < 0.01);
        }

        var quality = LayoutQuality.Measure(arranged, EdgeShapes);
        Assert.Equal(0, quality.Overlaps);
        Assert.Equal(0, quality.EdgesThroughShapes);
        Assert.Equal(quality.Crossings, result.Report!.CrossingsAfter);
        return arranged;
    }

    [Fact]
    public void Etages_SansDependanceEnBas_ChacunJusteAuDessusDeSaPlusHauteDependance()
    {
        var (app, services, domain, tools, tests) = (Project("App"), Project("Services"), Project("Domain"), Project("Outils"), Project("Tests"));
        var document = Dependencies([domain, tests, app, services, tools],
            [DependsOn(app, services), DependsOn(app, domain), DependsOn(services, domain), DependsOn(tests, app), DependsOn(tools, domain)]);

        var result = Engine.Compute(document);
        var arranged = ApplyAndCheck(document, result);

        var y = arranged.Nodes.ToDictionary(node => node.Title, node => node.Y);
        Assert.True(y["Tests"] < y["App"] && y["App"] < y["Services"] && y["Services"] < y["Domain"]);
        Assert.Equal(y["Services"], y["Outils"]);
        Assert.Equal(0, result.Report!.CrossingsAfter);
        Assert.True(result.Report.IsImproved);
    }

    [Fact]
    public void CycleRefuse_AvecLeMessageQuiLeCite()
    {
        var (a, b) = (Project("A"), Project("B"));
        var error = Assert.Throws<LayoutException>(() => Engine.Compute(new DiagramDocument { Nodes = [a, b], Edges = [DependsOn(a, b), DependsOn(b, a)] }));
        Assert.Equal("le diagramme contient une dépendance circulaire (A → B → A)", error.Message);
    }

    [Fact]
    public void Arbre_SansAucunCroisement()
    {
        // Arbre binaire inversé : 15 projets, chacun dépend de ses deux « enfants ».
        var nodes = Enumerable.Range(0, 15).Select(index => Project($"P{index}", x: (index * 7919) % 1000, y: (index * 104729) % 700)).ToList();
        var edges = Enumerable.Range(0, 7).SelectMany(index => new[] { DependsOn(nodes[index], nodes[2 * index + 1]), DependsOn(nodes[index], nodes[2 * index + 2]) });
        var document = Dependencies(nodes, edges);

        var result = Engine.Compute(document);
        ApplyAndCheck(document, result);
        Assert.Equal(0, result.Report!.CrossingsAfter);
    }

    [Fact]
    public void GrapheQuelconque_ReglesRespecteesEtCalculDeterministe()
    {
        var nodes = Enumerable.Range(0, 30).Select(index => Project($"P{index}", width: 120 + index % 4 * 30)).ToList();
        var edges = new List<DiagramEdge>();
        for (var index = 1; index < nodes.Count; index++)
        {
            // Dépendances vers des projets d’indice plus petit : aucun cycle.
            for (var step = 1; step <= 3; step++)
            {
                var dependency = (index * 31 + step * 17) % index;
                if (edges.All(edge => edge.SourceId != nodes[index].Id || edge.TargetId != nodes[dependency].Id))
                    edges.Add(DependsOn(nodes[index], nodes[dependency]));
            }
        }
        var document = Dependencies(nodes, edges);

        var first = Engine.Compute(document);
        var second = Engine.Compute(document);
        ApplyAndCheck(document, first);

        Assert.Equal(first.NodePositions, second.NodePositions);
        Assert.All(first.EdgeRoutes!, pair => Assert.Equal(pair.Value, second.EdgeRoutes![pair.Key]));
        output.WriteLine($"Croisements : {first.Report!.CrossingsBefore} → {first.Report.CrossingsAfter}");
    }

    [Fact]
    public void Avancement_CroissantJusquaUn_SansChangerLeResultat()
    {
        var nodes = Enumerable.Range(0, 12).Select(index => Project($"P{index}", x: (11 - index) * 200)).ToList();
        var edges = Enumerable.Range(1, 11).Select(index => DependsOn(nodes[index], nodes[(index * 7) % index])).ToList();
        var document = Dependencies(nodes, edges);
        var progress = new ArchiViewer.Tests.Support.RecordingProgress<LayoutProgress>();

        var followed = Engine.Compute(document, progress: progress);
        var alone = Engine.Compute(document);

        Assert.Equal(alone.NodePositions, followed.NodePositions);
        var fractions = progress.Values.Select(value => value.Fraction).ToList();
        Assert.True(fractions.Count > 2);
        Assert.All(fractions.Zip(fractions.Skip(1)), pair => Assert.True(pair.First <= pair.Second));
        Assert.Equal(1, fractions[^1]);
        var last = progress.Values[^1];
        Assert.Equal(followed.Report!.CrossingsBefore, last.Initial!.Crossings);
        Assert.Equal(followed.Report.CrossingsAfter, last.Best!.Crossings);
    }

    [Fact]
    public void DejaOptimise_RienAAmeliorer()
    {
        var (app, domain) = (Project("App"), Project("Domain"));
        var document = Dependencies([app, domain], [DependsOn(app, domain)]);
        var arranged = LayeredLayoutEngine.Arrange(document, Engine.Compute(document).NodePositions, Engine.Compute(document).EdgeRoutes!);

        Assert.False(Engine.Compute(arranged).Report!.IsImproved);
    }

    [Fact]
    public void SolutionArchiViewer_SansChevauchementNiLienSousUneForme()
    {
        var analyzer = new ServiceCollection().AddArchiViewerDotNetAnalysis().BuildServiceProvider()
            .GetRequiredService<ICodeAnalyzerCatalog>().Find("dotnet")!;
        var document = analyzer.Analyze(Path.Combine(SolutionWorkspace.RepositoryRoot, "ArchiViewer.slnx"), new AnalysisOptionValues()).Document;
        document.Kind = DiagramKind.Dependencies;

        var started = DateTime.UtcNow;
        var result = Engine.Compute(document);
        var elapsed = DateTime.UtcNow - started;
        ApplyAndCheck(document, result);

        var report = result.Report!;
        output.WriteLine($"{document.Nodes.Count} formes, {document.Edges.Count} liens, {elapsed.TotalMilliseconds:0} ms");
        output.WriteLine($"Croisements : {report.CrossingsBefore} → {report.CrossingsAfter} ; " +
                         $"sous une forme : {report.EdgesThroughShapesBefore} → {report.EdgesThroughShapesAfter}");
        Assert.True(report.CrossingsAfter <= report.CrossingsBefore);
    }

    [Fact]
    public void Enregistrement_ConseillePourLesDependances()
    {
        var catalog = new ServiceCollection().AddArchiViewerLayeredLayout().BuildServiceProvider().GetRequiredService<ILayoutEngineCatalog>();
        Assert.Equal("arbre", catalog.RecommendedFor(DiagramKind.Dependencies)!.Id);
        Assert.Equal("Arbre de dépendances", catalog.Engines.Single().DisplayName);
    }
}
