using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.App.Services;

/// <summary>
/// Hauteur du titre d’un texte, mesurée comme à l’écran : police du diagramme, 14, semi-gras, retour à la ligne.
/// </summary>
/// <summary>
/// Encombrement exact du libellé d’un lien, tel que <c>EdgeElement</c> l’affiche (police du diagramme, taille,
/// marges et largeur maximale de <see cref="EdgeLabelStyle"/>).
/// <para>
/// L’optimiseur l’appelle depuis plusieurs fils d’arrière-plan : on utilise donc <see cref="FormattedText"/>, qui
/// n’est pas lié au fil de l’interface (contrairement à un <see cref="TextBlock"/>), et un cache partagé.
/// En cas d’échec, l’estimation sans interface graphique prend le relais.
/// </para>
/// </summary>
public sealed class WpfEdgeLabelMeasurer(DiagramAppearance appearance) : IEdgeLabelMeasurer
{
    private readonly ConcurrentDictionary<(string Font, string Label), Size2D?> _cache = new();

    public Size2D? Measure(string? label)
    {
        if (!EdgeLabelStyle.IsVisible(label))
            return null;
        return _cache.GetOrAdd((appearance.DiagramFontFamily, label!), key => MeasureExactly(key.Font, key.Label));
    }

    private static Size2D? MeasureExactly(string font, string label)
    {
        try
        {
            var text = new FormattedText(
                label,
                CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily(font), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
                EdgeLabelStyle.FontSize,
                Brushes.Black,
                pixelsPerDip: 1.0)
            {
                MaxTextWidth = EdgeLabelStyle.MaximumTextWidth,
                TextAlignment = TextAlignment.Center
            };
            return new Size2D(
                Math.Ceiling(text.WidthIncludingTrailingWhitespace) + 2 * EdgeLabelStyle.HorizontalPadding,
                Math.Ceiling(text.Height) + 2 * EdgeLabelStyle.VerticalPadding);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException)
        {
            return EstimatedEdgeLabelMeasurer.Instance.Measure(label);
        }
    }
}
