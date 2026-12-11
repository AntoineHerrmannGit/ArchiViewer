using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Persistence.Import;

/// <summary>
/// Positions d’un diagramme importé : si des formes placées sortent du canevas (coordonnées négatives, comme en DOT),
/// tout est décalé pour qu’elles commencent à la marge ; les positions valides ne bougent pas. Les formes sans
/// position sont ensuite posées en grille, sous les autres.
/// </summary>
public static class ImportPlacement
{
    /// <summary>Marge entre le bord du canevas et les formes.</summary>
    public const double Margin = 60;

    /// <summary>Pas de la grille, en largeur et en hauteur.</summary>
    public const double ColumnSpacing = 240;
    public const double RowSpacing = 180;

    /// <summary>Place le document ; renvoie vrai si des formes ont été posées en grille (mise en page conseillée).</summary>
    public static bool Place(DiagramDocument document, IReadOnlySet<Guid> unplaced)
    {
        var placed = document.Nodes.Where(node => !unplaced.Contains(node.Id)).ToList();
        if (placed.Count > 0)
        {
            var waypoints = document.Edges.SelectMany(edge => edge.Waypoints).ToList();
            var shiftX = Shift(placed.Select(node => node.X).Concat(waypoints.Select(point => point.X)).Min());
            var shiftY = Shift(placed.Select(node => node.Y).Concat(waypoints.Select(point => point.Y)).Min());
            foreach (var node in placed)
            {
                node.X += shiftX;
                node.Y += shiftY;
            }
            foreach (var edge in document.Edges.Where(edge => edge.Waypoints.Count > 0))
                edge.Waypoints = edge.Waypoints.Select(point => new DiagramPoint(point.X + shiftX, point.Y + shiftY)).ToList();
        }

        var grid = document.Nodes.Where(node => unplaced.Contains(node.Id)).ToList();
        if (grid.Count == 0)
            return false;

        var top = placed.Count > 0 ? placed.Max(node => node.Y + node.Height) + RowSpacing / 2 : Margin;
        var columns = (int)Math.Ceiling(Math.Sqrt(grid.Count));
        for (var index = 0; index < grid.Count; index++)
        {
            grid[index].X = Margin + index % columns * ColumnSpacing;
            grid[index].Y = top + index / columns * RowSpacing;
        }
        return true;
    }

    /// <summary>Décalage qui ramène un minimum négatif à la marge ; aucun s’il est déjà positif ou nul.</summary>
    private static double Shift(double minimum) => minimum < 0 ? Margin - minimum : 0;
}
