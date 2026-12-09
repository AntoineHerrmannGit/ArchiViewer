using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Estimation sans interface graphique, prudente (elle surestime légèrement) : chaque caractère compte pour une
/// largeur moyenne, et les mots passent à la ligne comme à l’affichage. L’application la remplace par une mesure exacte.
/// </summary>
public sealed class EstimatedEdgeLabelMeasurer : IEdgeLabelMeasurer
{
    /// <summary>Largeur moyenne d’un caractère, en fraction de la taille de police.</summary>
    public const double CharacterWidthFactor = 0.56;

    /// <summary>Hauteur d’une ligne, en fraction de la taille de police.</summary>
    public const double LineHeightFactor = 1.34;

    public static EstimatedEdgeLabelMeasurer Instance { get; } = new();

    public Size2D? Measure(string? label)
    {
        if (!EdgeLabelStyle.IsVisible(label))
            return null;

        var characterWidth = EdgeLabelStyle.FontSize * CharacterWidthFactor;
        var lines = 0;
        var widest = 0.0;
        foreach (var paragraph in label!.Replace("\r\n", "\n").Split('\n'))
        {
            // Retour à la ligne glouton, mot par mot ; un mot trop long occupe plusieurs lignes.
            var lineWidth = 0.0;
            lines++;
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var wordWidth = word.Length * characterWidth;
                var needed = lineWidth == 0 ? wordWidth : lineWidth + characterWidth + wordWidth;
                if (needed <= EdgeLabelStyle.MaximumTextWidth || lineWidth == 0)
                {
                    lineWidth = needed;
                }
                else
                {
                    widest = Math.Max(widest, lineWidth);
                    lines++;
                    lineWidth = wordWidth;
                }
                while (lineWidth > EdgeLabelStyle.MaximumTextWidth)
                {
                    lines++;
                    lineWidth -= EdgeLabelStyle.MaximumTextWidth;
                    widest = EdgeLabelStyle.MaximumTextWidth;
                }
            }
            widest = Math.Max(widest, lineWidth);
        }

        return new Size2D(
            Math.Min(EdgeLabelStyle.MaximumTextWidth, widest) + 2 * EdgeLabelStyle.HorizontalPadding,
            lines * EdgeLabelStyle.FontSize * LineHeightFactor + 2 * EdgeLabelStyle.VerticalPadding);
    }
}
