using ArchiViewer.Analysis.Text;

namespace ArchiViewer.Tests.Support;

/// <summary>
/// Mesure factice : largeur fixe par caractère, une ligne par « \n » (pas de retour à la ligne automatique), selon
/// le style. Elle compte ses appels.
/// </summary>
public sealed class FakeAnalysisTextMeasurer : IAnalysisTextMeasurer
{
    public const double TitleCharacterWidth = 12;
    public const double BodyCharacterWidth = 4;
    public const double TitleLineHeight = 20;
    public const double BodyLineHeight = 15;

    public int Calls { get; private set; }

    public double MeasureWidth(string line, AnalysisTextStyle style)
    {
        Calls++;
        return line.Length * (style == AnalysisTextStyle.Title ? TitleCharacterWidth : BodyCharacterWidth);
    }

    public double MeasureHeight(string text, AnalysisTextStyle style, double maxWidth)
    {
        Calls++;
        return text.Split('\n').Length * (style == AnalysisTextStyle.Title ? TitleLineHeight : BodyLineHeight);
    }
}
