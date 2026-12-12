using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Geometry;

/// <summary>Chemins des liens Manhattan automatiques : I, Z, L, U, détours, et choix du meilleur.</summary>
public sealed class ManhattanPathChoiceTests
{
    private static readonly EdgeShapeBuilder Builder = new(EdgeRouterCatalog.CreateDefault());

    private static DiagramNode Node(double x, double y, double width = 100, double height = 50) =>
        new() { X = x, Y = y, Width = width, Height = height };

    private static EdgeLink Link(DiagramNode source, DiagramNode target, EdgeRouting routing = EdgeRouting.Manhattan) =>
        new(new DiagramEdge { SourceId = source.Id, TargetId = target.Id, Routing = routing }, source, target);

    private static List<Point2D> Points(EdgeShape shape) => PathFlattening.Flatten(shape.Figure);

    private static Point2D[]? Build(ManhattanPath path, DiagramNode source, DiagramNode target) =>
        ManhattanPaths.Build(path, NodeGeometry.GetCenter(source), NodeGeometry.GetCenter(target),
            NodeGeometry.GetBounds(source), NodeGeometry.GetBounds(target));

    [Fact]
    public void CotesQuiSeFontFace_Z_PisteAuMilieu()
    {
        // Source (centre 50, 25), cible (centre 350, 325) : piste au milieu de l’espace vertical (50 → 300).
        var points = Build(new ManhattanPath(NodeSide.Bottom, NodeSide.Top), Node(0, 0), Node(300, 300))!;
        Assert.Equal([new Point2D(50, 175), new Point2D(350, 175)], points);
    }

    [Fact]
    public void CotesPerpendiculaires_L_UnCoinAuCroisementDesAplombs()
    {
        var points = Build(new ManhattanPath(NodeSide.Bottom, NodeSide.Left), Node(0, 0), Node(300, 300))!;
        Assert.Equal([new Point2D(50, 325)], points);
    }

    [Fact]
    public void MemeCote_U_AuDelaDeLaFormeLaPlusAvancee()
    {
        // Les deux sorties à droite, 24 px au-delà de la cible (bord droit 400).
        var points = Build(new ManhattanPath(NodeSide.Right, NodeSide.Right), Node(0, 0), Node(300, 300))!;
        Assert.Equal([new Point2D(424, 25), new Point2D(424, 325)], points);
    }

    [Fact]
    public void CotesOpposesSansSeFaireFace_QuatreCoins()
    {
        // La source part par le haut vers une cible située en dessous : sortie de 24 px, couloir, retour.
        var points = Build(new ManhattanPath(NodeSide.Top, NodeSide.Bottom), Node(0, 100), Node(300, 300))!;
        Assert.Equal(4, points.Length);
        Assert.Equal(new Point2D(50, 76), points[0]);
        Assert.Equal(new Point2D(350, 374), points[^1]);
    }

    [Fact]
    public void EspaceTropCourtPourUnZ_QuatreCoinsParLeCouloir()
    {
        // 30 px d’espace vertical : deux sorties de 24 px n’y tiennent pas ; le chemin passe par le couloir entre les
        // formes (x = 200), chaque sortie gardant ses 24 px.
        Assert.Equal(
            [new Point2D(50, 74), new Point2D(200, 74), new Point2D(200, 56), new Point2D(350, 56)],
            Build(new ManhattanPath(NodeSide.Bottom, NodeSide.Top), Node(0, 0), Node(300, 80))!);
    }

    [Fact]
    public void FormeEntreLesSorties_CheminImpossible()
    {
        // Cible juste sous la source : un U par le bas traverserait la cible.
        Assert.Null(Build(new ManhattanPath(NodeSide.Bottom, NodeSide.Bottom), Node(0, 0), Node(20, 100)));
    }

    [Fact]
    public void SansDefaut_TraceParDefaut()
    {
        List<EdgeLink> links = [Link(Node(0, 0), Node(300, 300))];
        var arrangement = Builder.Arrange(links);
        Assert.Empty(arrangement.Memory.Paths);
        Assert.Equal(4, Points(arrangement.Shapes[0]!).Count);
    }

    [Fact]
    public void LienSousUneForme_PrendUnAutreChemin_SansCroisement()
    {
        // Le Z de C vers B passerait sous A et croiserait A → B : C → B prend un L (un coin), arrivée à gauche de B.
        var (a, b, c) = (Node(233, 245, 180, 80), Node(345, 387, 180, 80), Node(112, 142, 100, 80));
        List<EdgeLink> links = [Link(a, b), Link(c, b)];

        var ordinary = Builder.Arrange(links, EdgeLayoutMemory.Empty).Shapes;
        Assert.Equal(1, LinkCrossings.Count(links, ordinary));

        var arrangement = Builder.Arrange(links);
        Assert.Equal(0, LinkCrossings.Count(links, arrangement.Shapes));
        Assert.Equal(new ManhattanPath(NodeSide.Bottom, NodeSide.Left), arrangement.Memory.Paths[links[1].Edge.Id]);
        Assert.Equal(3, Points(arrangement.Shapes[1]!).Count);
        Assert.DoesNotContain(Points(arrangement.Shapes[1]!).Zip(Points(arrangement.Shapes[1]!).Skip(1)),
            segment => Geometry2D.SegmentEntersShape(segment.First, segment.Second, NodeGeometry.GetBounds(a), a.Shape, 2));
    }

    [Fact]
    public void ZEtLienDroitEntreDeuxFormes_LeZChangeDeChemin()
    {
        // Démo : Service de paiement (rectangle) au-dessus de Contrôle de fraude (losange), décalé de 143 px. Le Z du
        // lien Manhattan et le lien droit entre les deux centres se croisaient forcément, quel que soit leur ordre.
        var paiement = Node(2933, 2073, 220, 128);
        var fraude = new DiagramNode { X = 2790, Y = 2469, Width = 220, Height = 128, Shape = DiagramShapeKind.Diamond };
        List<EdgeLink> links = [Link(paiement, fraude), Link(fraude, paiement, EdgeRouting.Straight)];

        Assert.Equal(1, LinkCrossings.Count(links, Builder.Arrange(links, EdgeLayoutMemory.Empty).Shapes));
        var arrangement = Builder.Arrange(links);
        Assert.Equal(0, LinkCrossings.Count(links, arrangement.Shapes));
        Assert.True(arrangement.Memory.Paths.ContainsKey(links[0].Edge.Id));
    }

    [Theory]
    [InlineData(130, 70)]
    [InlineData(120, 60)]
    [InlineData(-140, 65)]
    public void FormesTresProches_SortiesDe24PxAuMoins(double x, double y)
    {
        // Moins de 48 px d’espace en hauteur comme en largeur : le tracé par défaut aurait des sorties trop courtes.
        var (a, b) = (Node(200, 200), Node(200 + x, 200 + y));
        List<EdgeLink> links = [Link(a, b)];
        var points = Points(Builder.Arrange(links).Shapes[0]!);

        static double Distance(DiagramNode node, Point2D point)
        {
            var bounds = NodeGeometry.GetBounds(node);
            return Math.Max(Math.Max(bounds.Left - point.X, point.X - bounds.Right), Math.Max(bounds.Top - point.Y, point.Y - bounds.Bottom));
        }
        Assert.True(points.Count >= 3);
        Assert.True(Distance(a, points[1]) >= ManhattanPaths.ExitLength - 0.5, $"départ : {Distance(a, points[1])}");
        Assert.True(Distance(b, points[^2]) >= ManhattanPaths.ExitLength - 0.5, $"arrivée : {Distance(b, points[^2])}");
    }

    [Fact]
    public void CheminFige_GardeLeCheminMemorise()
    {
        var (a, b, c) = (Node(233, 245, 180, 80), Node(345, 387, 180, 80), Node(112, 142, 100, 80));
        List<EdgeLink> links = [Link(a, b), Link(c, b)];
        var arrangement = Builder.Arrange(links);

        var frozen = Builder.Arrange(links, arrangement.Memory).Shapes;
        Assert.Equal(Points(arrangement.Shapes[1]!), Points(frozen[1]!));
    }
}
