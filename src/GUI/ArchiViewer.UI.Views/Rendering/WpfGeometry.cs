using System.Windows;
using System.Windows.Media;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.UI.Views.Rendering;

/// <summary>Conversion des tracés calculés par ArchiViewer.Geometry en géométries WPF figées.</summary>
public static class WpfGeometry
{
    public static Point ToPoint(this Point2D point) => new(point.X, point.Y);

    public static Point2D ToPoint2D(this Point point) => new(point.X, point.Y);

    /// <summary>Tracé d’un lien : figures ouvertes et non remplies.</summary>
    public static PathGeometry CreateStroke(PathFigure2D figure)
    {
        var geometry = new PathGeometry([CreateFigure(figure, isFilled: false)]);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Contour fermé et rempli (forme dessinée par un tracé).</summary>
    public static PathGeometry CreateShape(PathFigure2D figure)
    {
        var geometry = new PathGeometry([CreateFigure(figure, isFilled: true)]);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Contour fermé et rempli, avec des traits intérieurs ouverts (bord du couvercle d’un cylindre).</summary>
    public static PathGeometry CreateShape(PathFigure2D figure, IReadOnlyList<PathFigure2D> details)
    {
        var geometry = new PathGeometry([CreateFigure(figure, isFilled: true), .. details.Select(detail => CreateFigure(detail, isFilled: false))]);
        geometry.Freeze();
        return geometry;
    }

    public static PointCollection CreateArrow(ArrowHead arrow)
    {
        var points = new PointCollection(arrow.Points.Select(ToPoint));
        points.Freeze();
        return points;
    }

    private static PathFigure CreateFigure(PathFigure2D figure, bool isFilled)
    {
        var result = new PathFigure { StartPoint = figure.Start.ToPoint(), IsClosed = figure.IsClosed, IsFilled = isFilled };
        foreach (var segment in figure.Segments)
        {
            result.Segments.Add(segment switch
            {
                CubicBezierSegment2D cubic => new BezierSegment(cubic.Control1.ToPoint(), cubic.Control2.ToPoint(), cubic.End.ToPoint(), true),
                QuadraticBezierSegment2D quadratic => new QuadraticBezierSegment(quadratic.Control.ToPoint(), quadratic.End.ToPoint(), true),
                _ => new LineSegment(segment.End.ToPoint(), true)
            });
        }
        return result;
    }
}
