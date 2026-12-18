using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Layout.Physics;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Search;
using ArchiViewer.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Layout;

/// <summary>Passe de finition de l’optimiseur physique : les liens trop longs sont raccourcis.</summary>
public sealed class LinkPullSearchTests
{
    private static readonly IEdgeShapeBuilder EdgeShapes =
        new ServiceCollection().AddArchiViewerGeometry().BuildServiceProvider().GetRequiredService<IEdgeShapeBuilder>();

    private static readonly PhysicsLayoutOptions Options = new();

    private static DiagramNode Node(double x, double y) => new() { X = x, Y = y, Width = 180, Height = 100 };

    private static DiagramEdge Edge(DiagramNode source, DiagramNode target) => new() { SourceId = source.Id, TargetId = target.Id };

    private static LayoutScore Pull(LayoutModel model) =>
        LinkPullSearch.Apply(model, new LayoutEvaluator(model, EdgeShapes, Options).Evaluate(),
            options => new LayoutEvaluator(model, EdgeShapes, options), Options, CancellationToken.None);

    [Fact]
    public void Candidats_LiensLongsSeulement_DesMoinsReliesAuxPlusRelies()
    {
        // A – B – C en chaîne : seul le lien B – C est long ; C (un lien) passe avant B (deux liens), A n’est pas tirée.
        var a = Node(0, 0);
        var b = Node(300, 0);
        var c = Node(1000, 0);
        var model = LayoutModel.Build(new DiagramDocument { Nodes = [a, b, c], Edges = [Edge(a, b), Edge(b, c)] });

        Assert.Equal([2, 1], LinkPullSearch.Candidates(model, Options));
    }

    [Fact]
    public void FeuilleEloignee_Rapprochee_SansAutreDefaut()
    {
        var a = Node(0, 0);
        var b = Node(300, 0);
        var c = Node(1000, 0);
        var model = LayoutModel.Build(new DiagramDocument { Nodes = [a, b, c], Edges = [Edge(a, b), Edge(b, c)] });
        var (ax, bx) = (model.CenterX[0], model.CenterX[1]);

        var score = Pull(model);

        Assert.InRange(LinkPullSearch.Gap(model, 2, 1), 79, 81);
        Assert.Equal(model.CenterY[1], model.CenterY[2], 3);
        Assert.Equal((0, 0, 0), (score.Overlaps, score.EdgesThroughShapes, score.Crossings));
        Assert.Equal((ax, bx), (model.CenterX[0], model.CenterX[1]));
        Assert.Empty(new LayoutEvaluator(model, EdgeShapes, Options).FindEdgesNearShapes());
    }

    [Fact]
    public void FormeADeuxLiens_TireeParSesLiens_SansAutreDefaut()
    {
        // A et C sont proches et reliées à D ; B, reliée à A et à C, est loin en dessous. B remonte entre A et C.
        var a = Node(0, 0);
        var c = Node(400, 0);
        var d = Node(200, -250);
        var b = Node(200, 900);
        var model = LayoutModel.Build(new DiagramDocument
        {
            Nodes = [a, c, d, b],
            Edges = [Edge(a, d), Edge(c, d), Edge(b, a), Edge(b, c)],
        });
        var (cost, by) = (LinkPullSearch.LengthCost(model, Options), model.CenterY[3]);

        var score = Pull(model);

        Assert.True(model.CenterY[3] < by - Options.PullMinimumGain, "B est remontée");
        Assert.True(LinkPullSearch.LengthCost(model, Options) < cost - Options.PullMinimumGain);
        Assert.Equal((0, 0, 0), (score.Overlaps, score.EdgesThroughShapes, score.Crossings));
        Assert.Empty(new LayoutEvaluator(model, EdgeShapes, Options).FindEdgesNearShapes());
    }

    [Fact]
    public void LengthCost_CarreDesExcesRapporteALaLongueurDeRepos()
    {
        // Écarts de bord à bord : A – B 120 px (40 de trop : 40² / 320 = 5), B – C 50 px (rien).
        var a = Node(0, 0);
        var b = Node(300, 0);
        var c = Node(530, 0);
        var model = LayoutModel.Build(new DiagramDocument { Nodes = [a, b, c], Edges = [Edge(a, b), Edge(b, c)] });

        Assert.Equal(5, LinkPullSearch.LengthCost(model, Options), 3);
    }

    [Fact]
    public void FormeEntreDeuxVoisinesEloignees_VaVersLeMilieu()
    {
        // B est collée à A et très loin de C (A et C ont chacune une autre voisine proche) : un long lien et un court
        // valent moins que deux liens moyens, B descend entre les deux.
        var b = Node(0, 200);
        var a = Node(0, 0);
        var c = Node(0, 1300);
        var d = Node(-300, 0);
        var e = Node(-300, 1300);
        var model = LayoutModel.Build(new DiagramDocument
        {
            Nodes = [b, a, c, d, e],
            Edges = [Edge(b, a), Edge(b, c), Edge(a, d), Edge(c, e)],
        });

        var score = Pull(model);

        Assert.InRange(Math.Max(LinkPullSearch.Gap(model, 0, 1), LinkPullSearch.Gap(model, 0, 2)), 0, 700);
        Assert.Equal((0, 0, 0), (score.Overlaps, score.EdgesThroughShapes, score.Crossings));
    }

    [Fact]
    public void LengthCost_UnTresLongLienCoutePlusQueDeuxMoyens()
    {
        // B entre A et C : liens de 100 et 900 px, puis de 500 et 500 px.
        var a = Node(0, 0);
        var c = Node(0, 1300);
        var b = Node(0, 200);
        var model = LayoutModel.Build(new DiagramDocument { Nodes = [a, c, b], Edges = [Edge(b, a), Edge(b, c)] });
        var unbalanced = LinkPullSearch.LengthCost(model, Options);

        model.MoveBody(2, 0, 400);

        Assert.True(LinkPullSearch.LengthCost(model, Options) < unbalanced * 0.6);
    }

    [Fact]
    public void TirageBloque_SautEnDernierRecours()
    {
        // C est reliée à B, mais un long lien D – E fait un mur entre elles : tirer C ferait croiser B – C et D – E.
        // Le tirage n’aboutit pas ; C saute à une place du bon côté du mur, au bord de B.
        var b = Node(0, 300);
        var c = Node(1100, 300);
        var d = Node(550, -400);
        var e = Node(550, 1000);
        var model = LayoutModel.Build(new DiagramDocument { Nodes = [b, c, d, e], Edges = [Edge(b, c), Edge(d, e)] });
        var before = new LayoutEvaluator(model, EdgeShapes, Options).Evaluate();
        var gap = LinkPullSearch.Gap(model, 1, 0);

        var score = Pull(model);

        Assert.True(score.Crossings <= before.Crossings);
        Assert.Equal((0, 0), (score.Overlaps, score.EdgesThroughShapes));
        Assert.True(LinkPullSearch.Gap(model, 1, 0) < gap - Options.PullMinimumGain, "C s’est rapprochée de B");
    }

    [Fact]
    public void FeuilleEloignee_SansCroisementAjoute()
    {
        // B en haut, C reliée à B seule tout en bas ; à gauche de la colonne B – C, un lien vertical D – E. Aucun
        // croisement au départ : les places à gauche de B croiseraient D – E, C se rapproche sans les prendre.
        var b = Node(400, 0);
        var c = Node(400, 900);
        var d = Node(100, 300);
        var e = Node(100, 900);
        var model = LayoutModel.Build(new DiagramDocument { Nodes = [b, c, d, e], Edges = [Edge(b, c), Edge(d, e)] });
        var before = new LayoutEvaluator(model, EdgeShapes, Options).Evaluate();

        var score = Pull(model);

        Assert.Equal(0, before.Crossings);
        Assert.Equal((0, 0, 0), (score.Overlaps, score.EdgesThroughShapes, score.Crossings));
        Assert.True(LinkPullSearch.Gap(model, 1, 0) < 700, "C s’est rapprochée de B");
    }

    [Fact]
    public void Optimiser_Demo_FeuillesPlusProches_SansAutreDefaut()
    {
        var shortened = Measure(new PhysicsLayoutOptions());
        var untouched = Measure(new PhysicsLayoutOptions { PullLinks = false });

        Assert.True(shortened.Total < untouched.Total, $"{shortened.Total} ≥ {untouched.Total}");
        Assert.True(shortened.Longest < untouched.Longest, $"{shortened.Longest} ≥ {untouched.Longest}");
        Assert.True(shortened.Report.CrossingsAfter <= untouched.Report.CrossingsAfter);
        Assert.Equal((0, 0), (shortened.Report.OverlapsAfter, shortened.Report.EdgesThroughShapesAfter));
        Assert.True(shortened.Report.EdgesNearShapesAfter <= untouched.Report.EdgesNearShapesAfter);
    }

    [Fact]
    public void Optimiser_Demo_Deterministe()
    {
        var first = new PhysicsLayoutEngine(EdgeShapes).Compute(Demo()).NodePositions;
        var second = new PhysicsLayoutEngine(EdgeShapes).Compute(Demo()).NodePositions;

        Assert.Equal(first.OrderBy(pair => pair.Key), second.OrderBy(pair => pair.Key));
    }

    private static DiagramDocument Demo() => TestServices.Serializer.Deserialize(File.ReadAllText(TestServices.DemoPath));

    /// <summary>Optimise la démo et mesure les liens des feuilles : longueur cumulée et plus long (bord à bord).</summary>
    private static (double Total, double Longest, ArchiViewer.Layout.LayoutReport Report) Measure(PhysicsLayoutOptions options)
    {
        var document = Demo();
        var result = new PhysicsLayoutEngine(EdgeShapes, options).Compute(document);
        foreach (var node in document.Nodes)
        {
            if (result.NodePositions.TryGetValue(node.Id, out var position))
                (node.X, node.Y) = (position.X, position.Y);
        }
        var model = LayoutModel.Build(document);
        var gaps = model.Movers
            .Where(body => model.MoverNeighbors(body).Count == 1)
            .Select(body => LinkPullSearch.Gap(model, body, model.MoverNeighbors(body)[0]))
            .ToList();
        return (gaps.Sum(), gaps.Max(), result.Report!);
    }
}
