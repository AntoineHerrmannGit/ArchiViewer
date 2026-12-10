using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using ArchiViewer.Analysis.Text;
using ArchiViewer.Editing.Text;
using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.App.Services;

/// <summary>
/// Mesure du texte des analyses avec la police du diagramme, comme <c>NodeElement</c> l’affiche (titre en 14 px
/// semi-gras, zone de texte en 12 px). L’analyse tourne en arrière-plan : on utilise <see cref="FormattedText"/>,
/// qui n’est pas lié au fil de l’interface, avec un cache partagé des largeurs. En cas d’échec, l’estimation sans
/// interface graphique prend le relais.
/// </summary>
public sealed class WpfAnalysisTextMeasurer(DiagramAppearance appearance) : IAnalysisTextMeasurer
{
    private readonly ConcurrentDictionary<(string Font, AnalysisTextStyle Style, string Line), double> _widths = new();

    public double MeasureWidth(string line, AnalysisTextStyle style) =>
        _widths.GetOrAdd((appearance.DiagramFontFamily, style, line), key =>
        {
            try
            {
                return Math.Ceiling(Format(key.Font, key.Style, key.Line).WidthIncludingTrailingWhitespace);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException)
            {
                return EstimatedAnalysisTextMeasurer.Instance.MeasureWidth(key.Line, key.Style);
            }
        });

    public double MeasureHeight(string text, AnalysisTextStyle style, double maxWidth)
    {
        try
        {
            var formatted = Format(appearance.DiagramFontFamily, style, text);
            formatted.MaxTextWidth = Math.Max(1, maxWidth);
            return Math.Ceiling(formatted.Height);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException)
        {
            return EstimatedAnalysisTextMeasurer.Instance.MeasureHeight(text, style, maxWidth);
        }
    }

    private static FormattedText Format(string font, AnalysisTextStyle style, string text) => new(
        text,
        CultureInfo.CurrentUICulture,
        FlowDirection.LeftToRight,
        new Typeface(
            new FontFamily(font),
            FontStyles.Normal,
            style == AnalysisTextStyle.Title ? FontWeights.SemiBold : FontWeights.Normal,
            FontStretches.Normal),
        style == AnalysisTextStyle.Title ? NoteLayout.TitleFontSize : NoteLayout.BodyFontSize,
        Brushes.Black,
        pixelsPerDip: 1.0);
}
