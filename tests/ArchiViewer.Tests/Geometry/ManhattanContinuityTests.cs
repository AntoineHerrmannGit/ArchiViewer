using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing.Routes;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Tests.Geometry;

/// <summary>
/// Un lien Manhattan ne saute pas quand on fait glisser une de ses formes : d’une image à la suivante (2 px de
/// déplacement), le tracé dessiné ne bouge que de quelques pixels. Seul écart admis : un Z dont la piste passe sous
/// 12 px devient droit, ses jambes se rejoignant à mi-chemin (6 px chacune).
/// </summary>
public sealed class ManhattanContinuityTests
{
    private const double Step = 2;

    /// <summary>
    /// Écart toléré entre deux images : le pas, l’arrondi de l’aplatissement, et la moitié de la piste la plus courte
    /// (12 px) quand un Z devient droit.
    /// </summary>
    private const double Tolerance = 2 * Step + 1 + 6;

    private static readonly EdgeShapeBuilder Builder = new(EdgeRouterCatalog.CreateDefault());

    private static DiagramNode Node(double x, double y, double width = 160, double height = 70) =>
        new() { X = x, Y = y, Width = width, Height = height };

    private static DiagramEdge Edge(DiagramNode source, DiagramNode target) =>
        new() { SourceId = source.Id, TargetId = target.Id, Routing = EdgeRouting.Manhattan };

    /// <summary>Points du tracé dessiné, tous les 2 px.</summary>
    private static List<Point2D> Sample(DiagramEdge edge, DiagramNode source, DiagramNode target)
    {
        var points = PathFlattening.Flatten(Builder.Build(edge, source, target).Figure);
        var samples = new List<Point2D> { points[0] };
        for (var index = 1; index < points.Count; index++)
        {
            var (from, to) = (points[index - 1], points[index]);
            var count = Math.Max(1, (int)Math.Ceiling((to - from).Length / 2));
            for (var step = 1; step <= count; step++)
                samples.Add(from + (to - from) * (step / (double)count));
        }
        return samples;
    }

    /// <summary>Distance de Hausdorff entre deux tracés échantillonnés.</summary>
    private static double Distance(List<Point2D> first, List<Point2D> second)
    {
        static double Directed(List<Point2D> from, List<Point2D> to) =>
            from.Max(point => to.Min(other => (other - point).Length));
        return Math.Max(Directed(first, second), Directed(second, first));
    }

    /// <summary>
    /// Fait glisser la cible de <paramref name="from"/> à <paramref name="to"/> en un seul geste et renvoie les sauts.
    /// </summary>
    private static List<string> DragTarget(DiagramNode source, Point2D from, Point2D to) => Drag(source, from, to, false);

    /// <summary>
    /// Fait glisser une forme de <paramref name="from"/> à <paramref name="to"/> en un seul geste, l’autre restant à
    /// <paramref name="fixedNode"/> : la cible si <paramref name="moveSource"/> est faux, la source sinon.
    /// </summary>
    private static List<string> Drag(DiagramNode fixedNode, Point2D from, Point2D to, bool moveSource)
    {
        var movedNode = Node(from.X, from.Y);
        var (source, target) = moveSource ? (movedNode, fixedNode) : (fixedNode, movedNode);
        var frozen = WaypointMove.Automatic(source, target);
        var jumps = new List<string>();
        // Première image : le tracé automatique affiché avant le geste, que le gel des coins ne doit pas changer.
        List<Point2D>? previous = Sample(Edge(source, target), source, target);
        var steps = (int)Math.Ceiling((to - from).Length / Step);
        for (var step = 0; step <= steps; step++)
        {
            var position = from + (to - from) * (step / (double)steps);
            (movedNode.X, movedNode.Y) = (position.X, position.Y);
            var edge = Edge(source, target);
            edge.Waypoints = WaypointMove.Apply(EdgeRouting.Manhattan, frozen, source, target, moveSource, !moveSource, position - from);
            var current = Sample(edge, source, target);
            if (previous is not null && Distance(previous, current) is var jump && jump > Tolerance)
                jumps.Add($"forme en ({position.X:0}, {position.Y:0}) : saut de {jump:0} px");
            previous = current;
        }
        return jumps;
    }

    public static TheoryData<double, double, double, double> Glissements => new()
    {
        // Sous la source, de gauche à droite : segment droit, puis Z, sans saut.
        { -400, 300, 600, 300 },
        { 600, 300, -400, 300 },
        // Sous la source, en s’en rapprochant puis en s’en éloignant.
        { 300, 500, 300, 120 },
        { 20, 120, 20, 600 },
    };

    [Theory]
    [MemberData(nameof(Glissements))]
    public void CibleGlissee_SansSaut(double fromX, double fromY, double toX, double toY)
    {
        var source = Node(400, 400);
        var jumps = DragTarget(source, new Point2D(400 + fromX, 400 + fromY), new Point2D(400 + toX, 400 + toY));
        Assert.True(jumps.Count == 0, string.Join(Environment.NewLine, jumps.Take(10)));
    }

    [Theory]
    [MemberData(nameof(Glissements))]
    public void SourceGlissee_SansSaut(double fromX, double fromY, double toX, double toY)
    {
        var target = Node(400, 400);
        var jumps = Drag(target, new Point2D(400 + fromX, 400 + fromY), new Point2D(400 + toX, 400 + toY), true);
        Assert.True(jumps.Count == 0, string.Join(Environment.NewLine, jumps.Take(10)));
    }

    [Fact]
    public void CibleGlisseeACote_UnSeulSautEnPassantDeVerticalAHorizontal()
    {
        // La cible descend à droite de la source : le lien part vers le bas tant qu’elle est au-dessus, puis de côté
        // quand elles sont côte à côte, puis vers le bas. Il ne change de sens qu’à ces deux passages.
        var source = Node(400, 400);
        var jumps = DragTarget(source, new Point2D(900, 100), new Point2D(900, 800));
        Assert.True(jumps.Count <= 2, string.Join(Environment.NewLine, jumps));
    }
}
