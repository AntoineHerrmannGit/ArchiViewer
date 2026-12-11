using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Découpe d’un tracé calculé d’un centre à l’autre : il commence là où il sort de la forme source et s’arrête là où
/// il entre dans la forme cible (contours de <see cref="NodeOutline"/>, écart compris). Si les deux formes se
/// chevauchent au point que le tracé ne sort jamais de l’une avant d’entrer dans l’autre, il est gardé entier.
/// </summary>
public static class EdgeClipping
{
    /// <summary>Échantillons par segment pour trouver la sortie d’une courbe (les droites n’en demandent qu’un).</summary>
    private const int CurveSamples = 16;

    /// <summary>Divisions par deux pour situer la sortie (paramètre à 1/2²⁰ près : moins d’un centième de pixel).</summary>
    private const int BisectionSteps = 20;

    public static PathFigure2D Clip(PathFigure2D figure, DiagramNode source, DiagramNode target)
    {
        ArgumentNullException.ThrowIfNull(figure);
        var starts = new Point2D[figure.Segments.Count];
        var current = figure.Start;
        for (var index = 0; index < starts.Length; index++)
        {
            starts[index] = current;
            current = figure.Segments[index].End;
        }

        var exit = FindExit(figure, starts, source);
        var entry = FindEntry(figure, starts, target);
        if (exit is not { } first || entry is not { } last ||
            first.Index > last.Index || first.Index == last.Index && first.T >= last.T)
            return figure;

        var segments = new List<PathSegment2D>();
        for (var index = first.Index; index <= last.Index; index++)
        {
            var from = index == first.Index ? first.T : 0;
            var to = index == last.Index ? last.T : 1;
            segments.Add(Slice(starts[index], figure.Segments[index], from, to));
        }
        return new PathFigure2D(PointAt(starts[first.Index], figure.Segments[first.Index], first.T), segments);
    }

    /// <summary>Premier point du tracé hors de la source (null si le tracé y reste entièrement).</summary>
    private static (int Index, double T)? FindExit(PathFigure2D figure, Point2D[] starts, DiagramNode source)
    {
        if (!NodeOutline.Contains(source, figure.Start))
            return (0, 0);

        for (var index = 0; index < starts.Length; index++)
        {
            var segment = figure.Segments[index];
            var samples = segment is LineSegment2D ? 1 : CurveSamples;
            var inside = 0d;
            for (var sample = 1; sample <= samples; sample++)
            {
                var t = (double)sample / samples;
                if (NodeOutline.Contains(source, PointAt(starts[index], segment, t)))
                {
                    inside = t;
                    continue;
                }
                return (index, Bisect(starts[index], segment, source, inside, t));
            }
        }
        return null;
    }

    /// <summary>Dernier point du tracé hors de la cible (null si le tracé y est entièrement).</summary>
    private static (int Index, double T)? FindEntry(PathFigure2D figure, Point2D[] starts, DiagramNode target)
    {
        var lastIndex = starts.Length - 1;
        if (lastIndex < 0)
            return null;
        if (!NodeOutline.Contains(target, figure.Segments[lastIndex].End))
            return (lastIndex, 1);

        for (var index = lastIndex; index >= 0; index--)
        {
            var segment = figure.Segments[index];
            var samples = segment is LineSegment2D ? 1 : CurveSamples;
            var inside = 1d;
            for (var sample = samples - 1; sample >= 0; sample--)
            {
                var t = (double)sample / samples;
                if (NodeOutline.Contains(target, PointAt(starts[index], segment, t)))
                {
                    inside = t;
                    continue;
                }
                return (index, Bisect(starts[index], segment, target, inside, t));
            }
        }
        return null;
    }

    /// <summary>Paramètre du passage du contour entre un point intérieur et un point extérieur.</summary>
    private static double Bisect(Point2D start, PathSegment2D segment, DiagramNode node, double inside, double outside)
    {
        if (segment is LineSegment2D)
        {
            var from = PointAt(start, segment, inside);
            var to = PointAt(start, segment, outside);
            if (NodeOutline.LineExit(node, from, to) is { } exact)
                return inside + (outside - inside) * exact;
        }

        for (var step = 0; step < BisectionSteps; step++)
        {
            var middle = (inside + outside) / 2;
            if (NodeOutline.Contains(node, PointAt(start, segment, middle)))
                inside = middle;
            else
                outside = middle;
        }
        return outside;
    }

    private static Point2D PointAt(Point2D start, PathSegment2D segment, double t) => segment switch
    {
        CubicBezierSegment2D cubic => CubicPoint(start, cubic.Control1, cubic.Control2, cubic.End, t),
        QuadraticBezierSegment2D quadratic => PointAt(start, ToCubic(start, quadratic), t),
        _ => start + (segment.End - start) * t
    };

    /// <summary>Partie [from, to] d’un segment (algorithme de De Casteljau pour les courbes).</summary>
    private static PathSegment2D Slice(Point2D start, PathSegment2D segment, double from, double to)
    {
        switch (segment)
        {
            case CubicBezierSegment2D cubic:
            {
                var (p0, p1, p2, p3) = (start, cubic.Control1, cubic.Control2, cubic.End);
                if (to < 1)
                    (p0, p1, p2, p3) = SplitBefore(p0, p1, p2, p3, to);
                if (from > 0)
                    (p0, p1, p2, p3) = SplitAfter(p0, p1, p2, p3, from / to);
                return new CubicBezierSegment2D(p1, p2, p3);
            }
            case QuadraticBezierSegment2D quadratic:
                return Slice(start, ToCubic(start, quadratic), from, to);
            default:
                return new LineSegment2D(start + (segment.End - start) * to);
        }
    }

    private static (Point2D, Point2D, Point2D, Point2D) SplitBefore(Point2D p0, Point2D p1, Point2D p2, Point2D p3, double t)
    {
        var a = Lerp(p0, p1, t);
        var b = Lerp(p1, p2, t);
        var c = Lerp(p2, p3, t);
        var d = Lerp(a, b, t);
        var e = Lerp(b, c, t);
        return (p0, a, d, Lerp(d, e, t));
    }

    private static (Point2D, Point2D, Point2D, Point2D) SplitAfter(Point2D p0, Point2D p1, Point2D p2, Point2D p3, double t)
    {
        var a = Lerp(p0, p1, t);
        var b = Lerp(p1, p2, t);
        var c = Lerp(p2, p3, t);
        var d = Lerp(a, b, t);
        var e = Lerp(b, c, t);
        return (Lerp(d, e, t), e, c, p3);
    }

    private static CubicBezierSegment2D ToCubic(Point2D start, QuadraticBezierSegment2D quadratic) =>
        new(start + (quadratic.Control - start) * (2d / 3), quadratic.End + (quadratic.Control - quadratic.End) * (2d / 3), quadratic.End);

    /// <summary>Point d’une Bézier cubique (sans tangente : appelé très souvent par l’optimiseur).</summary>
    private static Point2D CubicPoint(Point2D p0, Point2D p1, Point2D p2, Point2D p3, double t)
    {
        var u = 1 - t;
        var a = u * u * u;
        var b = 3 * u * u * t;
        var c = 3 * u * t * t;
        var d = t * t * t;
        return new Point2D(a * p0.X + b * p1.X + c * p2.X + d * p3.X, a * p0.Y + b * p1.Y + c * p2.Y + d * p3.Y);
    }

    private static Point2D Lerp(Point2D from, Point2D to, double t) => from + (to - from) * t;
}
