using System.Windows;
using System.Windows.Media;
using ArchiViewer.UI.Controls.Rendering;

namespace ArchiViewer.UI.Controls.Themes;

/// <summary>Écrit les pinceaux du thème dans un dictionnaire de ressources (en général celui de l’application).</summary>
public static class ThemeResources
{
    public static void Apply(ResourceDictionary resources, bool dark, bool showGrid)
    {
        foreach (var (key, light, darkHex) in ThemePalette.Colors)
            resources[key] = DiagramBrushes.Solid(dark ? darkHex : light);

        var accent = DiagramBrushes.ParseColor(dark ? "#635BFF" : "#557665");
        resources[ThemePalette.MarqueeFillBrush] = Freeze(new SolidColorBrush(Color.FromArgb(35, accent.R, accent.G, accent.B)));
        var grid = CreateGridBrush(dark);
        resources[ThemePalette.GridBrush] = grid;
        resources[ThemePalette.CanvasBackgroundBrush] = showGrid ? grid : resources[ThemePalette.CanvasSurfaceBrush];
    }

    /// <summary>Grille de 24 px : fond uni et deux traits (haut et gauche).</summary>
    public static DrawingBrush CreateGridBrush(bool dark)
    {
        var (background, line) = ThemePalette.GetGridColors(dark);
        var drawing = new DrawingGroup();
        drawing.Children.Add(new GeometryDrawing(DiagramBrushes.Solid(background), null, new RectangleGeometry(new Rect(0, 0, 24, 24))));
        drawing.Children.Add(new GeometryDrawing
        {
            Pen = new Pen(DiagramBrushes.Solid(line), 1),
            Geometry = new GeometryGroup
            {
                Children =
                {
                    new LineGeometry(new Point(0, 0), new Point(24, 0)),
                    new LineGeometry(new Point(0, 0), new Point(0, 24))
                }
            }
        });
        return Freeze(new DrawingBrush(drawing)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 24, 24),
            ViewportUnits = BrushMappingMode.Absolute
        });
    }

    private static T Freeze<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
