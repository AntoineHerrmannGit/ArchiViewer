using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ArchiViewer.Geometry.Shapes.Outlines;
using ShapeElement = System.Windows.Shapes.Shape;
using WpfEllipse = System.Windows.Shapes.Ellipse;
using WpfPath = System.Windows.Shapes.Path;
using WpfRectangle = System.Windows.Shapes.Rectangle;

namespace ArchiViewer.UI.Views.Rendering;

/// <summary>
/// Éléments WPF qui dessinent un contour (<see cref="ShapeOutline"/>) : le fond, le trait et le découpage d’une image.
/// Seule la manière de dessiner (<see cref="OutlineDrawing"/>) compte ici : un nouveau type de forme dessiné par un
/// tracé n’a rien à ajouter.
/// </summary>
public static class OutlineVisuals
{
    /// <summary>Fond de la forme ; son pinceau est posé ensuite (<see cref="Border.Background"/> ou <see cref="ShapeElement.Fill"/>).</summary>
    public static FrameworkElement CreateFill(ShapeOutline outline, double width, double height) => outline.Drawing switch
    {
        OutlineDrawing.Ellipse => new WpfEllipse(),
        OutlineDrawing.Path => new WpfPath { Data = CreatePathGeometry(outline, width, height), Stretch = Stretch.Fill },
        _ => new Border { CornerRadius = new CornerRadius(outline.CornerRadius), Background = Brushes.Transparent }
    };

    /// <summary>Trait du contour, transparent au clic ; sa couleur et son épaisseur sont posées ensuite.</summary>
    public static ShapeElement CreateStroke(ShapeOutline outline, double width, double height) => outline.Drawing switch
    {
        OutlineDrawing.Ellipse => new WpfEllipse { Fill = Brushes.Transparent },
        OutlineDrawing.Path => new WpfPath
        {
            Data = WpfGeometry.CreateShape(Figure(outline, width, height), outline.CreateDetails(width, height)),
            Fill = Brushes.Transparent,
            Stretch = Stretch.Fill,
            IsHitTestVisible = false
        },
        _ => new WpfRectangle
        {
            RadiusX = outline.CornerRadius,
            RadiusY = outline.CornerRadius,
            Fill = Brushes.Transparent,
            IsHitTestVisible = false
        }
    };

    /// <summary>Découpage d’une image personnalisée à la forme du contour.</summary>
    public static System.Windows.Media.Geometry CreateClip(ShapeOutline outline, double width, double height) => outline.Drawing switch
    {
        OutlineDrawing.Ellipse => new EllipseGeometry(new Rect(0, 0, width, height)),
        OutlineDrawing.Path => CreatePathGeometry(outline, width, height),
        _ => new RectangleGeometry(new Rect(0, 0, width, height), outline.CornerRadius, outline.CornerRadius)
    };

    private static PathGeometry CreatePathGeometry(ShapeOutline outline, double width, double height) =>
        WpfGeometry.CreateShape(Figure(outline, width, height));

    private static Geometry.Paths.PathFigure2D Figure(ShapeOutline outline, double width, double height) =>
        outline.CreateFigure(width, height)
            ?? throw new InvalidOperationException("Un contour dessiné par un tracé doit fournir son tracé.");
}
