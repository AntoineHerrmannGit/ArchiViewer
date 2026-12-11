using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Assemble la forme d’un lien à partir de sa figure : libellé au milieu de la figure, flèches orientées selon ses
/// extrémités, poignée calculée sur le tracé complet. Commun au tracé dessiné et au tracé de recherche.
/// </summary>
internal static class EdgeShapeAssembler
{
    public static EdgeShape Assemble(
        IEdgeRouter router, SingleTargetRoute route, PathFigure2D figure, EdgeEndOffsets offsets)
    {
        var edge = route.Edge;
        var (anchor, tangent) = GetMidpoint(figure);
        var (first, last) = GetArrowDirections(figure);
        var end = figure.Segments.Count > 0 ? figure.Segments[^1].End : figure.Start;
        var isStroked = edge.StrokeStyle != LineStyle.Transparent;
        return new EdgeShape(
            figure,
            anchor,
            tangent,
            EdgeLabelPlacement.GetCenter(anchor, tangent, edge.LabelOffsetAlong, edge.LabelOffsetPerpendicular),
            ArrowHead.Create(figure.Start, first),
            isStroked && edge.Direction == EdgeDirection.Both,
            ArrowHead.Create(end, last),
            isStroked && edge.Direction is EdgeDirection.Forward or EdgeDirection.Both,
            router.GetEditHandle(route),
            offsets);
    }

    /// <summary>
    /// Milieu de la figure, où s’ancre le libellé : à mi-longueur d’une ligne brisée, au paramètre ½ d’une courbe
    /// seule, sinon à mi-longueur de son approximation.
    /// </summary>
    private static (Point2D Position, Vector2D Tangent) GetMidpoint(PathFigure2D figure)
    {
        if (figure.Segments.All(segment => segment is LineSegment2D))
            return PolylineMath.GetMidpoint(figure.GetControlPolygon().ToArray());
        if (figure.Segments is [CubicBezierSegment2D cubic])
            return BezierMath.GetCubicPointAndTangent(figure.Start, cubic.Control1, cubic.Control2, cubic.End, 0.5);
        return PolylineMath.GetMidpoint(PathFlattening.Flatten(figure));
    }

    /// <summary>
    /// Points qui orientent les flèches : la direction de la figure à son départ (First) et à son arrivée (Last), prise
    /// sur le premier et le dernier segment (point de contrôle d’une courbe, autre extrémité d’une droite).
    /// </summary>
    public static (Point2D First, Point2D Last) GetArrowDirections(PathFigure2D figure)
    {
        var points = figure.GetControlPolygon().ToArray();
        var (start, end) = (points[0], points[^1]);
        var first = end;
        for (var index = 1; index < points.Length; index++)
        {
            if ((points[index] - start).LengthSquared > 1e-9)
            {
                first = points[index];
                break;
            }
        }
        var last = start;
        for (var index = points.Length - 2; index >= 0; index--)
        {
            if ((points[index] - end).LengthSquared > 1e-9)
            {
                last = points[index];
                break;
            }
        }
        return (first, last);
    }
}
