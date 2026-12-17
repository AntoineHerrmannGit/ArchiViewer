using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Écartement des libellés au dessin : un libellé qui en recouvrirait un autre glisse le long de son lien
/// (<see cref="Fractions"/>), ses décalages réglés par l’utilisateur restant appliqués. Les liens sont pris dans
/// l’ordre : un libellé déjà placé ne bouge plus. Un libellé qui ne recouvre aucun autre reste au milieu de son lien.
/// Calculé au dessin, sans rien enregistrer.
/// </summary>
public static class EdgeLabelSpreading
{
    /// <summary>Écart minimal (pixels) entre deux libellés.</summary>
    public const double Gap = 2;

    /// <summary>Places essayées le long du lien (fraction de sa longueur), dans l’ordre.</summary>
    public static readonly double[] Fractions = [0.5, 0.35, 0.65, 0.25, 0.75, 0.15, 0.85];

    /// <summary>
    /// Formes des liens, libellés écartés. Parmi les places qui ne recouvrent aucun libellé déjà placé, la première
    /// qu’aucun autre lien ne traverse et qui ne recouvre aucune forme de <paramref name="obstacles"/> est préférée,
    /// puis la première qui ne recouvre aucune forme, puis la première tout court.
    /// </summary>
    public static EdgeShape?[] Apply(
        IReadOnlyList<EdgeLink> links, IReadOnlyList<EdgeShape?> shapes, IEdgeLabelMeasurer measurer,
        IReadOnlyList<DiagramNode> obstacles)
    {
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(shapes);
        ArgumentNullException.ThrowIfNull(measurer);
        ArgumentNullException.ThrowIfNull(obstacles);
        var result = shapes.ToArray();
        var placed = new List<Rect2D>();
        var bounds = obstacles.Select(NodeGeometry.GetBounds).ToArray();
        var lines = result.Select(shape => shape is null ? [] : PathFlattening.Flatten(shape.Figure)).ToArray();
        for (var index = 0; index < links.Count; index++)
        {
            if (result[index] is not { } shape || measurer.Measure(links[index].Edge.Label) is not { } size)
                continue;
            var edge = links[index].Edge;
            var current = Frame(shape.LabelCenter, size);
            if (!placed.Any(other => Touches(current, other)))
            {
                placed.Add(current);
                continue;
            }

            // Meilleure place : (rang de préférence, place) ; 0 = ni forme ni autre lien, 1 = pas de forme, 2 = libre.
            (int Rank, Point2D Anchor, Vector2D Tangent, Rect2D Frame)? best = null;
            foreach (var fraction in Fractions.Skip(1))
            {
                var (anchor, tangent) = PolylineMath.GetPointAt(lines[index], fraction);
                var frame = Frame(EdgeLabelPlacement.GetCenter(anchor, tangent, edge.LabelOffsetAlong, edge.LabelOffsetPerpendicular), size);
                if (placed.Any(other => Touches(frame, other)))
                    continue;
                var rank = bounds.Any(rect => rect.IntersectsWith(frame)) ? 2 : CrossedByOther(lines, index, frame) ? 1 : 0;
                if (best is null || rank < best.Value.Rank)
                    best = (rank, anchor, tangent, frame);
                if (rank == 0)
                    break;
            }
            if (best is not { } chosen)
            {
                placed.Add(current);
                continue;
            }
            result[index] = shape with { LabelAnchor = chosen.Anchor, LabelTangent = chosen.Tangent, LabelCenter = chosen.Frame.Center };
            placed.Add(chosen.Frame);
        }
        return result;
    }

    /// <summary>Vrai si un autre lien que <paramref name="own"/> traverse le cadre.</summary>
    private static bool CrossedByOther(List<Point2D>[] lines, int own, Rect2D frame)
    {
        for (var index = 0; index < lines.Length; index++)
        {
            if (index == own)
                continue;
            var line = lines[index];
            for (var point = 1; point < line.Count; point++)
            {
                if (Geometry2D.SegmentEntersShape(line[point - 1], line[point], frame, DiagramShapeKind.Rectangle, 0))
                    return true;
            }
        }
        return false;
    }

    private static Rect2D Frame(Point2D center, Size2D size) =>
        new(center.X - size.Width / 2, center.Y - size.Height / 2, size.Width, size.Height);

    private static bool Touches(Rect2D first, Rect2D second) => first.Inflate(Gap).IntersectsWith(second);
}
