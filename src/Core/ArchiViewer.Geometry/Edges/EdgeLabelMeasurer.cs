using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Apparence du libellé d’un lien, commune à l’affichage et au calcul de son encombrement.</summary>
public static class EdgeLabelStyle
{
    /// <summary>Taille de la police (pixels).</summary>
    public const double FontSize = 11;

    /// <summary>Largeur maximale du cadre du libellé, marges comprises : au-delà, le texte passe à la ligne.</summary>
    public const double MaximumWidth = 220;

    /// <summary>Marge intérieure à gauche et à droite.</summary>
    public const double HorizontalPadding = 4;

    /// <summary>Marge intérieure en haut et en bas.</summary>
    public const double VerticalPadding = 2;

    /// <summary>Largeur disponible pour le texte lui-même.</summary>
    public const double MaximumTextWidth = MaximumWidth - 2 * HorizontalPadding;

    /// <summary>Vrai si le libellé est affiché (un libellé vide ou fait d’espaces ne l’est pas).</summary>
    public static bool IsVisible(string? label) => !string.IsNullOrWhiteSpace(label);
}

/// <summary>
/// Encombrement du libellé d’un lien (cadre affiché, marges comprises). L’optimiseur s’en sert pour qu’aucun
/// libellé ne recouvre une forme ni ne soit recouvert par elle. Les implémentations doivent pouvoir être appelées
/// depuis plusieurs fils à la fois : l’optimisation tourne en arrière-plan, sur plusieurs départs en parallèle.
/// </summary>
public interface IEdgeLabelMeasurer
{
    /// <summary>Taille du cadre du libellé affiché, ou null si le libellé n’est pas affiché.</summary>
    Size2D? Measure(string? label);
}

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
