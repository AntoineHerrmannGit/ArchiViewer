using System.Runtime.CompilerServices;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Compare deux paires de lignes brisées par identité (et non par contenu) : une ligne d’un arrangement ne change
/// jamais, si bien que la même paire d’objets donne toujours le même résultat.
/// </summary>
internal sealed class LinePairComparer : IEqualityComparer<(List<Point2D> First, List<Point2D> Second)>
{
    public static LinePairComparer Instance { get; } = new();

    public bool Equals((List<Point2D> First, List<Point2D> Second) x, (List<Point2D> First, List<Point2D> Second) y) =>
        ReferenceEquals(x.First, y.First) && ReferenceEquals(x.Second, y.Second);

    public int GetHashCode((List<Point2D> First, List<Point2D> Second) pair) =>
        HashCode.Combine(RuntimeHelpers.GetHashCode(pair.First), RuntimeHelpers.GetHashCode(pair.Second));
}
