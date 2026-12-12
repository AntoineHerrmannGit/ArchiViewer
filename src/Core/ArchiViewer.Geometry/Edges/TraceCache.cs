using ArchiViewer.Geometry.Paths;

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
        }
        _traces[(link, offsets)] = trace;
        return trace;
    }

    /// <summary>Forme du tracé (null s’il est impossible).</summary>
    public EdgeShape? Build(int link, EdgeEndOffsets offsets) => Get(link, offsets)?.Shape;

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
