using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Paths;

/// <summary>Calculs sur les lignes brisées.</summary>
public static class PolylineMath
{
    /// <summary>Point situé à mi-longueur et tangente unitaire du segment qui le porte.</summary>
    public static (Point2D Position, Vector2D Tangent) GetMidpoint(IReadOnlyList<Point2D> points)
    {
        var totalLength = 0d;
        for (var index = 1; index < points.Count; index++)
            totalLength += (points[index] - points[index - 1]).Length;

        if (totalLength < 0.001)
            return (points[0], Vector2D.UnitX);

        var remainingLength = totalLength / 2;
        for (var index = 1; index < points.Count; index++)
        {
            var segment = points[index] - points[index - 1];
            var segmentLength = segment.Length;
            if (segmentLength < 0.001)
                continue;

            if (remainingLength <= segmentLength)
            {
                segment /= segmentLength;
                return (points[index - 1] + segment * remainingLength, segment);
            }

            remainingLength -= segmentLength;
        }

        return (points[^1], (points[^1] - points[^2]).Normalized());
    }
}
