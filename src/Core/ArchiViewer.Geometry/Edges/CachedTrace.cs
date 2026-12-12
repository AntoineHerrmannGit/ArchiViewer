using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Tracé d’un lien, sa ligne brisée et son rectangle englobant, calculés une fois (<see cref="TraceCache"/>).</summary>
internal sealed record CachedTrace(EdgeShape Shape, List<Point2D> Line, Rect2D Box);
