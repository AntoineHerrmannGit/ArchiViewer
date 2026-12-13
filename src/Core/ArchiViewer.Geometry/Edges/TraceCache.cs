using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Tracés déjà calculés pendant un arrangement des liens (<see cref="EdgeEndSpreading.Arrange"/>). Les formes ne
/// bougent pas pendant l’arrangement : le tracé d’un lien ne dépend que de ses décalages, qui ne prennent que quelques
/// valeurs alors que l’écartement, le dénouage (jusqu’à 120 ordres par groupe) et le choix du chemin les essaient
/// très souvent. Le résultat est le même qu’en recalculant chaque fois. Les tracés essayés sont calculés sans leurs
/// poignées d’édition ; <see cref="Complete"/> calcule en entier les tracés retenus.
/// </summary>
internal sealed class TraceCache(IEdgeShapeBuilder builder, IReadOnlyList<EdgeLink> links)
{
    private readonly Dictionary<(int Link, EdgeEndOffsets Offsets), CachedTrace?> _traces = [];
    private readonly EdgeShapeBuilder? _drawn = builder as EdgeShapeBuilder;
    private readonly Dictionary<EdgeShape, CachedTrace> _byShape = new(ReferenceEqualityComparer.Instance);
    /// <summary>Paires de segments à partir desquelles le croisement de deux lignes est mémorisé.</summary>
    private const int MemorizedPairs = 4;

    private readonly Dictionary<(List<Point2D>, List<Point2D>), bool> _crossings = new(LinePairComparer.Instance);
    private readonly Dictionary<List<Point2D>, int> _shapesCrossed = new(ReferenceEqualityComparer.Instance);
    private IReadOnlyList<DiagramNode>? _obstacles;

    public IEdgeShapeBuilder Builder => builder;

    /// <summary>Tracé du lien d’indice <paramref name="link"/> avec ces décalages (null s’il est impossible).</summary>
    public CachedTrace? Get(int link, EdgeEndOffsets offsets)
    {
        if (_traces.TryGetValue((link, offsets), out var trace))
            return trace;
        if (TryBuild(links[link], offsets) is { } shape)
        {
            var line = PathFlattening.Flatten(shape.Figure);
            trace = new CachedTrace(shape, line, PolylineMath.GetBounds(line)!.Value);
            _byShape[shape] = trace;
        }
        _traces[(link, offsets)] = trace;
        return trace;
    }

    /// <summary>Forme du tracé (null s’il est impossible).</summary>
    public EdgeShape? Build(int link, EdgeEndOffsets offsets) => Get(link, offsets)?.Shape;

    /// <summary>Ligne brisée et rectangle englobant d’un tracé : ceux mémorisés s’il vient de ce cache.</summary>
    public (List<Point2D>? Line, Rect2D? Box) Trace(EdgeShape? shape) =>
        shape is not null && _byShape.TryGetValue(shape, out var trace) ? (trace.Line, trace.Box) : LinkTraces.Trace(shape);

    /// <summary>
    /// Les tracés <paramref name="first"/> (ligne <paramref name="a"/>) et <paramref name="second"/> (ligne
    /// <paramref name="b"/>) se croisent-ils (<see cref="LinkTraces.Cross"/>) ? Mémorisé par paire de lignes : le
    /// dénouage et le choix du chemin comparent souvent les mêmes tracés.
    /// </summary>
    /// <summary>
    /// Nombre de formes traversées par un tracé (<see cref="LinkTraces.ShapesCrossed"/>), mémorisé par ligne : les
    /// obstacles d’un arrangement sont toujours les mêmes.
    /// </summary>
    public int ShapesCrossed(EdgeLink link, List<Point2D> line, Rect2D box, IReadOnlyList<DiagramNode> obstacles)
    {
        if (!ReferenceEquals(obstacles, _obstacles))
        {
            _shapesCrossed.Clear();
            _obstacles = obstacles;
        }
        if (!_shapesCrossed.TryGetValue(line, out var count))
            _shapesCrossed[line] = count = LinkTraces.ShapesCrossed(link, line, box, obstacles);
        return count;
    }

    public bool Cross(int first, List<Point2D> a, Rect2D firstBox, int second, List<Point2D> b, Rect2D secondBox)
    {
        if (!firstBox.IntersectsWith(secondBox))
            return false;
        // Deux lignes courtes se comparent plus vite qu’on ne retrouve leur résultat.
        if ((a.Count - 1) * (b.Count - 1) <= MemorizedPairs)
            return LinkTraces.Cross(links[first], a, firstBox, links[second], b, secondBox);
        if (!_crossings.TryGetValue((a, b), out var crosses))
            _crossings[(a, b)] = crosses = LinkTraces.Cross(links[first], a, firstBox, links[second], b, secondBox);
        return crosses;
    }

    /// <summary>Tracés retenus, calculés en entier (poignées comprises) avec les décalages de chacun.</summary>
    public void Complete(EdgeShape?[] shapes)
    {
        if (_drawn is null)
            return;
        for (var index = 0; index < shapes.Length; index++)
        {
            if (shapes[index] is { } shape)
                shapes[index] = EdgeEndSpreading.TryBuild(builder, links[index], shape.EndOffsets) ?? shape;
        }
    }

    private EdgeShape? TryBuild(EdgeLink link, EdgeEndOffsets offsets)
    {
        if (_drawn is null)
            return EdgeEndSpreading.TryBuild(builder, link, offsets);
        try
        {
            return _drawn.Build(link.Edge, link.Source, link.Target, offsets, withHandles: false);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
