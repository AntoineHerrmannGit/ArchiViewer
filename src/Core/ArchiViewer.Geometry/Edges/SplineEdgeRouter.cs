using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Tracé en courbe de Bézier cubique.</summary>
public sealed class SplineEdgeRouter : IEdgeRouter
{
    public EdgeRouting Routing => EdgeRouting.Spline;

    /// <summary>
    /// Points de contrôle d’un lien à cible unique : point milieu décalé s’il est défini,
    /// sinon courbe passant par deux points d’interpolation (anciens points de contrôle
    /// relatifs aux centres des formes, ou tiers du segment).
    /// </summary>
    public static (Point2D First, Point2D Second) GetRouteControls(SingleTargetRoute route)
    {
        var (edge, start, end) = (route.Edge, route.Start, route.End);
        if (edge.SplinePointOffsetX is { } offsetX && edge.SplinePointOffsetY is { } offsetY)
        {
            var oneThird = (end - start) / 3;
            var offset = new Vector2D(offsetX, offsetY) * (4d / 3);
            return (start + oneThird + offset, start + oneThird * 2 + offset);
        }

        var interpolationPoint1 = GetInterpolationPoint(route, 1);
        var interpolationPoint2 = GetInterpolationPoint(route, 2);
        return GetBezierControls(start, end, interpolationPoint1, interpolationPoint2);
    }

    /// <summary>Contrôles d’un tronc ou d’une branche : courbure alternée selon l’index de branche.</summary>
    public static (Point2D First, Point2D Second) GetBranchControls(Point2D start, Point2D end, int branchIndex)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        var bend = branchIndex > 0 && length > 0
            ? Math.Min(36, length * 0.12) * (branchIndex % 2 == 0 ? -1 : 1)
            : 0;
        var normalX = length == 0 ? 0 : -dy / length;
        var normalY = length == 0 ? 0 : dx / length;
        return (
            new Point2D(start.X + dx / 3 + normalX * bend, start.Y + dy / 3 + normalY * bend),
            new Point2D(start.X + 2 * dx / 3 + normalX * bend, start.Y + 2 * dy / 3 + normalY * bend));
    }

    /// <summary>Contrôles de la Bézier passant par les points d’interpolation à t = 1/3 et t = 2/3.</summary>
    public static (Point2D First, Point2D Second) GetBezierControls(
        Point2D start, Point2D end, Point2D interpolationPoint1, Point2D interpolationPoint2)
    {
        var first = new Point2D(
            27 * interpolationPoint1.X - 8 * start.X - end.X,
            27 * interpolationPoint1.Y - 8 * start.Y - end.Y);
        var second = new Point2D(
            27 * interpolationPoint2.X - start.X - 8 * end.X,
            27 * interpolationPoint2.Y - start.Y - 8 * end.Y);
        return (
            new Point2D((2 * first.X - second.X) / 18, (2 * first.Y - second.Y) / 18),
            new Point2D((2 * second.X - first.X) / 18, (2 * second.Y - first.Y) / 18));
    }

    public IReadOnlyList<PathSegment2D> BuildSegments(SingleTargetRoute route)
    {
        var (control1, control2) = GetRouteControls(route);
        return [new CubicBezierSegment2D(control1, control2, route.End)];
    }

    public (Point2D Position, Vector2D Tangent) GetLabelAnchor(SingleTargetRoute route) => GetMidpoint(route);

    public (Point2D First, Point2D Last) GetArrowTangentPoints(SingleTargetRoute route)
    {
        var (control1, control2) = GetRouteControls(route);
        return GetTangentPoints(route.Start, control1, control2, route.End);
    }

    public IReadOnlyList<PathSegment2D> BuildBranchSegments(BranchRoute branch)
    {
        var (control1, control2) = GetBranchControls(branch.Start, branch.End, branch.BranchIndex);
        return [new CubicBezierSegment2D(control1, control2, branch.End)];
    }

    public (Point2D First, Point2D Last) GetBranchArrowTangentPoints(BranchRoute branch)
    {
        var (control1, control2) = GetBranchControls(branch.Start, branch.End, branch.BranchIndex);
        return GetTangentPoints(branch.Start, control1, control2, branch.End);
    }

    public Vector2D GetBranchTangentAtEnd(BranchRoute branch)
    {
        var (_, control2) = GetBranchControls(branch.Start, branch.End, branch.BranchIndex);
        return branch.End - control2;
    }

    public Point2D? GetEditHandle(SingleTargetRoute route) => GetMidpoint(route).Position;

    public EdgeRouteAdjustment? DragEditHandle(SingleTargetRoute route, Point2D point) =>
        new SplinePointAdjustment(
            point.X - (route.Start.X + route.End.X) / 2,
            point.Y - (route.Start.Y + route.End.Y) / 2);

    private static (Point2D Position, Vector2D Tangent) GetMidpoint(SingleTargetRoute route)
    {
        var (control1, control2) = GetRouteControls(route);
        return BezierMath.GetCubicPointAndTangent(route.Start, control1, control2, route.End, 0.5);
    }

    private static Point2D GetInterpolationPoint(SingleTargetRoute route, int index)
    {
        var (edge, source, target) = (route.Edge, route.Source, route.Target);
        if (index == 1 && edge.Control1OffsetX is { } firstX && edge.Control1OffsetY is { } firstY)
            return new Point2D(source.X + source.Width / 2 + firstX, source.Y + source.Height / 2 + firstY);
        if (index == 2 && edge.Control2OffsetX is { } secondX && edge.Control2OffsetY is { } secondY)
            return new Point2D(target.X + target.Width / 2 + secondX, target.Y + target.Height / 2 + secondY);

        var t = index == 1 ? 1d / 3 : 2d / 3;
        return new Point2D(route.Start.X + (route.End.X - route.Start.X) * t, route.Start.Y + (route.End.Y - route.Start.Y) * t);
    }

    private static (Point2D First, Point2D Last) GetTangentPoints(
        Point2D start, Point2D control1, Point2D control2, Point2D end) =>
        (control1 != start ? control1 : control2 != start ? control2 : end,
         control2 != end ? control2 : control1 != end ? control1 : start);
}
