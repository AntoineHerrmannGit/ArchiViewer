using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>Règles d’extension du canevas.</summary>
public static class CanvasExtent
{
    public const double InitialWidth = 1800;
    public const double InitialHeight = 1100;
    public const double GrowthWidth = 1800;
    public const double GrowthHeight = 1104;
    public const double ExpansionThreshold = 180;

    /// <summary>
    /// Agrandit le canevas pour qu’il reste une demi-fenêtre plus 180 de marge autour des formes,
    /// par blocs entiers de 1800 × 1104.
    /// </summary>
    public static CanvasGrowth ForContent(Rect2D? content, Size2D viewport, double zoom, Size2D canvas)
    {
        if (content is not { } bounds)
            return default;

        var marginX = viewport.Width / (2 * zoom) + ExpansionThreshold;
        var marginY = viewport.Height / (2 * zoom) + ExpansionThreshold;
        var prependX = bounds.Left < marginX ? Math.Ceiling((marginX - bounds.Left) / GrowthWidth) * GrowthWidth : 0;
        var prependY = bounds.Top < marginY ? Math.Ceiling((marginY - bounds.Top) / GrowthHeight) * GrowthHeight : 0;
        var appendX = Math.Max(0, Math.Ceiling((bounds.Right + marginX - canvas.Width) / GrowthWidth) * GrowthWidth);
        var appendY = Math.Max(0, Math.Ceiling((bounds.Bottom + marginY - canvas.Height) / GrowthHeight) * GrowthHeight);
        return new CanvasGrowth(prependX, prependY, appendX, appendY);
    }

    /// <summary>
    /// Extension pendant le défilement : un bloc est ajouté du côté où l’on s’approche du bord
    /// (à moins de 180 × zoom, ou d’un tiers de la fenêtre).
    /// </summary>
    public static CanvasGrowth ForScroll(
        double horizontalChange, double verticalChange,
        double horizontalOffset, double verticalOffset,
        Size2D viewport, Size2D extent, double zoom)
    {
        if (horizontalChange == 0 && verticalChange == 0)
            return default;

        var thresholdX = Math.Min(ExpansionThreshold * zoom, viewport.Width / 3);
        var thresholdY = Math.Min(ExpansionThreshold * zoom, viewport.Height / 3);
        var prependX = horizontalChange != 0 && horizontalOffset <= thresholdX;
        var prependY = verticalChange != 0 && verticalOffset <= thresholdY;
        var appendX = horizontalChange != 0 && extent.Width - horizontalOffset - viewport.Width <= thresholdX;
        var appendY = verticalChange != 0 && extent.Height - verticalOffset - viewport.Height <= thresholdY;
        return new CanvasGrowth(
            prependX ? GrowthWidth : 0,
            prependY ? GrowthHeight : 0,
            appendX ? GrowthWidth : 0,
            appendY ? GrowthHeight : 0);
    }

    /// <summary>
    /// Extension pour que le canevas couvre toute la vue quand le point <paramref name="anchor"/> du canevas est
    /// affiché à <paramref name="viewportPosition"/> (dézoom, fenêtre agrandie) : par blocs entiers de 1800 × 1104,
    /// du côté qui manque. Sans cela, la vue ne peut pas garder ce point en place et une bande hors du canevas reste
    /// vide.
    /// </summary>
    public static CanvasGrowth ForView(Point2D anchor, Point2D viewportPosition, Size2D viewport, double zoom, Size2D canvas)
    {
        var left = anchor.X - viewportPosition.X / zoom;
        var top = anchor.Y - viewportPosition.Y / zoom;
        var right = anchor.X + (viewport.Width - viewportPosition.X) / zoom;
        var bottom = anchor.Y + (viewport.Height - viewportPosition.Y) / zoom;
        return new CanvasGrowth(
            Blocks(-left, GrowthWidth),
            Blocks(-top, GrowthHeight),
            Blocks(right - canvas.Width, GrowthWidth),
            Blocks(bottom - canvas.Height, GrowthHeight));
    }

    /// <summary>Blocs entiers qui couvrent un manque (aucun si le manque est négligeable).</summary>
    private static double Blocks(double missing, double block) =>
        missing > 0.5 ? Math.Ceiling(missing / block) * block : 0;

    /// <summary>
    /// Taille du canevas après « zoom à 100 % » : la vue courante (centrée au même endroit)
    /// et les formes plus 180 de marge à droite et en bas, sans descendre sous la taille de la vue.
    /// </summary>
    public static Size2D FitSize(Point2D viewportCenter, Size2D viewport, Rect2D? content)
    {
        var contentRight = content is { } right ? right.Right + ExpansionThreshold : 0;
        var contentBottom = content is { } bottom ? bottom.Bottom + ExpansionThreshold : 0;
        var width = Math.Max(viewportCenter.X + viewport.Width / 2, contentRight);
        var height = Math.Max(viewportCenter.Y + viewport.Height / 2, contentBottom);
        return new Size2D(Math.Max(viewport.Width, width), Math.Max(viewport.Height, height));
    }

    /// <summary>Rectangle englobant des formes, ou null s’il n’y en a pas.</summary>
    public static Rect2D? GetContentBounds(IEnumerable<Domain.Diagrams.DiagramNode> nodes)
    {
        Rect2D? bounds = null;
        foreach (var node in nodes)
        {
            var rect = new Rect2D(node.X, node.Y, node.Width, node.Height);
            bounds = bounds is { } current ? current.Union(rect) : rect;
        }
        return bounds;
    }
}
