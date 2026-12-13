using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Poignée d’édition d’un tracé : un point d’une spline, ou un segment d’un tracé Manhattan.</summary>
/// <param name="Index">Indice du point de passage (spline) ou du segment (Manhattan, 0 = celui qui part de la source).</param>
/// <param name="Position">Position de la poignée : le point, ou le milieu de la partie visible du segment.</param>
public sealed record EdgeEditHandle(int Index, Point2D Position);
