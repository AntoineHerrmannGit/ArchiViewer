using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ArchiViewer.Editing.Text;
using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.App.Services;

/// <summary>Mesure des titres et des zones de texte des notes, avec les polices de <c>NodeElement</c> (fil de l’interface).</summary>
public sealed class WpfTextMeasurer(DiagramAppearance appearance) : INodeTextMeasurer
{
    private readonly TextBlock _title = new()
    {
        FontSize = NoteLayout.TitleFontSize,
        FontWeight = FontWeights.SemiBold,
        TextWrapping = TextWrapping.Wrap
    };

    private readonly TextBlock _body = new()
    {
        FontSize = NoteLayout.BodyFontSize,
        TextWrapping = TextWrapping.Wrap
    };

    public double MeasureHeight(string text, double width) => Measure(_title, text, width);

    public double MeasureBodyHeight(string text, double width) => Measure(_body, text, width);

    private double Measure(TextBlock block, string text, double width)
    {
        block.FontFamily = new FontFamily(appearance.DiagramFontFamily);
        block.Text = text;
        block.Width = width;
        block.Measure(new Size(width, double.PositiveInfinity));
        return block.DesiredSize.Height;
    }
}
