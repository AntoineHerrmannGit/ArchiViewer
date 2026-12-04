using ArchiViewer.Colors;
using ArchiViewer.Fillings;
using Models.Colors;
using Models.Shapes;
using System.Windows;
using System.Windows.Media;
using MediaColors = System.Windows.Media.Colors;

namespace ArchiViewer;

public partial class MainWindow
{
    private static SolidColorBrush Brush(ColorEnum color)
    {
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color.ToHex()));
    }

    private static SolidColorBrush Brush(string hex) =>
        new((Color)ColorConverter.ConvertFromString(hex));

    private static Brush GetLineStyleBrush(ColorEnum color, LineStyle style) =>
        style == LineStyle.Transparent ? Brushes.Transparent : Brush(color);

    private static DoubleCollection? GetLineDashArray(LineStyle style) => style switch
    {
        LineStyle.ShortDashed => new DoubleCollection { 1, 1 },
        LineStyle.Dashed => new DoubleCollection { 3, 2 },
        LineStyle.LongDashed => new DoubleCollection { 7, 3 },
        LineStyle.Dotted => new DoubleCollection { 0, 2 },
        _ => null
    };

    private static Point GetConnectionPoint(DiagramNode node, DiagramNode other)
        => GetConnectionPoint(node, GetCenter(other));

    private static Point GetConnectionPoint(DiagramNode node, Point otherCenter)
    {
        var centerX = node.X + node.Width / 2;
        var centerY = node.Y + node.Height / 2;
        var dx = otherCenter.X - centerX;
        var dy = otherCenter.Y - centerY;
        if (dx == 0 && dy == 0) return new Point(centerX, centerY);

        var scaleX = dx == 0 ? double.PositiveInfinity : node.Width / 2 / Math.Abs(dx);
        var scaleY = dy == 0 ? double.PositiveInfinity : node.Height / 2 / Math.Abs(dy);
        var scale = Math.Min(scaleX, scaleY);
        return new Point(centerX + dx * scale, centerY + dy * scale);
    }

    private static Brush GetFillBrush(DiagramNode node)
    {
        if (node.FillColor == ColorEnum.Transparent)
            return Brushes.Transparent;
        var fillColor = Brush(node.FillColor).Color;
        if (node.Filling == FillingStyle.Watercolor)
            return CreateWatercolorBrush(fillColor);
        if (node.Filling != FillingStyle.Striped)
            return Brush(node.FillColor);

        const double tileSize = 40;
        var paperColor = BlendColor(fillColor, MediaColors.White, 0.22);
        var pattern = new DrawingGroup();
        pattern.Children.Add(new GeometryDrawing(
            new SolidColorBrush(paperColor),
            null,
            new RectangleGeometry(new Rect(0, 0, tileSize, tileSize))));

        for (var index = 0; index < 58; index++)
        {
            var start = new Point(index * 17 % 44 - 2, index * 29 % 44 - 2);
            var length = 5 + index * 7 % 11;
            var angle = -0.55 + index % 9 * 0.13;
            var end = new Point(
                start.X + Math.Cos(angle) * length,
                start.Y + Math.Sin(angle) * length);
            var control = new Point(
                (start.X + end.X) / 2 + (index % 5 - 2) * 0.8,
                (start.Y + end.Y) / 2 + (index % 7 - 3) * 0.65);
            var strokeColor = index % 3 == 0
                ? BlendColor(fillColor, MediaColors.White, 0.25)
                : BlendColor(fillColor, MediaColors.Black, 0.12);
            strokeColor.A = (byte)(index % 4 == 0 ? 78 : 58);

            var stroke = new StreamGeometry();
            using (var context = stroke.Open())
            {
                context.BeginFigure(start, isFilled: false, isClosed: false);
                context.QuadraticBezierTo(control, end, isStroked: true, isSmoothJoin: true);
            }

            var pen = new Pen(
                new SolidColorBrush(strokeColor),
                1.1 + index % 4 * 0.35)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            pattern.Children.Add(new GeometryDrawing(null, pen, stroke));
        }

        return new DrawingBrush(pattern)
        {
            TileMode = TileMode.Tile,
            Viewbox = new Rect(0, 0, tileSize, tileSize),
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewport = new Rect(0, 0, tileSize, tileSize),
            ViewportUnits = BrushMappingMode.Absolute
        };
    }

    private static Brush CreateWatercolorBrush(Color fillColor)
    {
        const double width = 180;
        const double height = 120;
        var drawing = new DrawingGroup();
        drawing.Children.Add(new GeometryDrawing(
            new SolidColorBrush(BlendColor(fillColor, MediaColors.White, 0.12)),
            null,
            new RectangleGeometry(new Rect(0, 0, width, height))));

        var washes = new (double X, double Y, double RadiusX, double RadiusY, double Shade, byte Opacity)[]
        {
            (42, 38, 42, 28, 0.30, 82),
            (112, 43, 48, 34, -0.18, 68),
            (75, 88, 55, 27, 0.42, 58),
            (151, 87, 25, 21, -0.12, 45),
            (22, 94, 20, 17, -0.22, 38)
        };

        for (var index = 0; index < washes.Length; index++)
        {
            var wash = washes[index];
            var pigmentColor = wash.Shade >= 0
                ? BlendColor(fillColor, MediaColors.White, wash.Shade)
                : BlendColor(fillColor, MediaColors.Black, -wash.Shade);
            var brush = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),
                GradientOrigin = new Point(0.38 + index % 3 * 0.07, 0.36),
                RadiusX = 0.82,
                RadiusY = 0.78,
                MappingMode = BrushMappingMode.RelativeToBoundingBox
            };
            brush.GradientStops.Add(new GradientStop(
                Color.FromArgb(wash.Opacity, pigmentColor.R, pigmentColor.G, pigmentColor.B), 0));
            brush.GradientStops.Add(new GradientStop(
                Color.FromArgb((byte)(wash.Opacity * 0.45), pigmentColor.R, pigmentColor.G, pigmentColor.B), 0.58));
            brush.GradientStops.Add(new GradientStop(
                Color.FromArgb(0, pigmentColor.R, pigmentColor.G, pigmentColor.B), 1));

            var geometry = CreateWatercolorWash(
                wash.X, wash.Y, wash.RadiusX, wash.RadiusY, index);
            var edgeColor = BlendColor(pigmentColor, MediaColors.Black, 0.12);
            edgeColor.A = 22;
            drawing.Children.Add(new GeometryDrawing(
                brush,
                new Pen(new SolidColorBrush(edgeColor), 1),
                geometry));
        }

        var granulationColor = BlendColor(fillColor, MediaColors.Black, 0.16);
        for (var index = 0; index < 36; index++)
        {
            var x = (index * 47 + 13) % (int)width;
            var y = (index * 31 + 7) % (int)height;
            var radius = 0.45 + index % 3 * 0.25;
            var speckle = granulationColor;
            speckle.A = (byte)(index % 2 == 0 ? 17 : 10);
            drawing.Children.Add(new GeometryDrawing(
                new SolidColorBrush(speckle),
                null,
                new EllipseGeometry(new Point(x, y), radius, radius)));
        }

        return new DrawingBrush(drawing)
        {
            Stretch = Stretch.Fill,
            TileMode = TileMode.None
        };
    }

    private static Geometry CreateWatercolorWash(
        double centerX, double centerY, double radiusX, double radiusY, int variation)
    {
        var irregularity = 0.88 + variation % 4 * 0.045;
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(
                new Point(centerX, centerY - radiusY * irregularity),
                isFilled: true,
                isClosed: true);
            context.BezierTo(
                new Point(centerX + radiusX * 0.72, centerY - radiusY * 1.08),
                new Point(centerX + radiusX * 1.12, centerY - radiusY * 0.38),
                new Point(centerX + radiusX * 0.94, centerY + radiusY * 0.12),
                isStroked: true,
                isSmoothJoin: true);
            context.BezierTo(
                new Point(centerX + radiusX * 0.88, centerY + radiusY * 0.82),
                new Point(centerX + radiusX * 0.24, centerY + radiusY * 1.06),
                new Point(centerX - radiusX * 0.18, centerY + radiusY * 0.92),
                isStroked: true,
                isSmoothJoin: true);
            context.BezierTo(
                new Point(centerX - radiusX * 1.08, centerY + radiusY * 0.82),
                new Point(centerX - radiusX * 1.02, centerY - radiusY * 0.06),
                new Point(centerX - radiusX * 0.72, centerY - radiusY * 0.52),
                isStroked: true,
                isSmoothJoin: true);
            context.BezierTo(
                new Point(centerX - radiusX * 0.48, centerY - radiusY * 0.98),
                new Point(centerX - radiusX * 0.16, centerY - radiusY * 0.92),
                new Point(centerX, centerY - radiusY * irregularity),
                isStroked: true,
                isSmoothJoin: true);
        }

        geometry.Freeze();
        return geometry;
    }

    private static Color BlendColor(Color first, Color second, double amount) =>
        Color.FromRgb(
            (byte)Math.Round(first.R + (second.R - first.R) * amount),
            (byte)Math.Round(first.G + (second.G - first.G) * amount),
            (byte)Math.Round(first.B + (second.B - first.B) * amount));
}
