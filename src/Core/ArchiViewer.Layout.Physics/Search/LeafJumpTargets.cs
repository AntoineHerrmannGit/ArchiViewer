using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Places de repli pour une forme reliée à une seule autre, quand le tirage est bloqué : au bord de la voisine, dans la
/// direction actuelle puis seize directions de la plus proche à la plus éloignée, à chaque écart de
/// <see cref="PhysicsLayoutOptions.LeafGaps"/> (place du libellé du lien comprise). La forme y saute, sans pousser.
/// </summary>
internal static class LeafJumpTargets
{
    /// <summary>Place laissée de chaque côté du libellé d’un lien, entre lui et les deux formes.</summary>
    private const double LabelMargin = 24;

    /// <summary>Directions essayées autour de la voisine, en plus de la direction actuelle.</summary>
    private static readonly Point2D[] Directions = Enumerable.Range(0, 16)
        .Select(step => step * Math.PI / 8)
        .Select(angle => new Point2D(Math.Cos(angle), Math.Sin(angle)))
        .ToArray();

    /// <summary>
    /// Centres essayés pour la feuille : par direction (l’actuelle, puis seize directions de la plus proche à la
    /// plus éloignée), à chaque écart de <see cref="PhysicsLayoutOptions.LeafGaps"/>, du plus court au plus long.
    /// </summary>
    public static IEnumerable<Point2D> Of(LayoutModel model, PhysicsLayoutOptions options, int leaf, int neighbor)
    {
        var dx = model.CenterX[leaf] - model.CenterX[neighbor];
        var dy = model.CenterY[leaf] - model.CenterY[neighbor];
        var length = Math.Sqrt(dx * dx + dy * dy);
        var current = length < 1e-9 ? Directions[0] : new Point2D(dx / length, dy / length);
        var directions = Directions
            .OrderByDescending(direction => direction.X * current.X + direction.Y * current.Y)
            .Prepend(current);
        var label = LabelSize(model, leaf, neighbor);
        var seen = new HashSet<(long, long)>();
        foreach (var direction in directions)
        {
            // Le libellé du lien tient entre les deux formes, avec sa marge de chaque côté.
            var labelLength = label is { } size
                ? Math.Abs(direction.X) * size.Width + Math.Abs(direction.Y) * size.Height + 2 * LabelMargin
                : 0;
            foreach (var gap in options.LeafGaps)
            {
                var distance = HalfExtent(model, neighbor, direction) + HalfExtent(model, leaf, direction) + Math.Max(gap, labelLength);
                var target = new Point2D(
                    model.CenterX[neighbor] + direction.X * distance,
                    model.CenterY[neighbor] + direction.Y * distance);
                // Une place déjà essayée (libellé plus long que l’écart, direction actuelle sur un axe) ne l’est qu’une fois.
                if (seen.Add(((long)Math.Round(target.X), (long)Math.Round(target.Y))))
                    yield return target;
            }
        }
    }

    /// <summary>Demi-largeur d’une forme dans une direction (projection de son rectangle).</summary>
    private static double HalfExtent(LayoutModel model, int body, Point2D direction) =>
        Math.Abs(direction.X) * model.Width[body] / 2 + Math.Abs(direction.Y) * model.Height[body] / 2;

    /// <summary>Taille du plus grand libellé des liens entre la feuille et sa voisine, ou null.</summary>
    private static Size2D? LabelSize(LayoutModel model, int leaf, int neighbor)
    {
        Size2D? largest = null;
        foreach (var link in model.Links)
        {
            var ends = link.Ends.Select(end => model.Owner[end]).ToHashSet();
            if (!ends.Contains(leaf) || !ends.Contains(neighbor) || link.LabelSize is not { } size)
                continue;
            if (largest is not { } known || size.Width * size.Height > known.Width * known.Height)
                largest = size;
        }
        return largest;
    }
}
