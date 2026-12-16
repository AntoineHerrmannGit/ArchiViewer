using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>
/// Tracé d’un <see cref="ProportionalOutline"/> ramené au carré unité : figure et traits entre (0, 0) et (1, 1),
/// polygone aplati dans le repère [-1, 1]² centré.
/// </summary>
internal sealed record UnitShape(PathFigure2D Figure, IReadOnlyList<PathFigure2D> Details, Point2D[] Polygon);
