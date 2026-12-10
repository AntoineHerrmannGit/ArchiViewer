namespace ArchiViewer.Analysis.Text;

/// <summary>
/// Estimation prudente, valable aussi pour les polices larges (Comic Sans MS, Verdana) : chaque caractère compte
/// pour une largeur fixe, et une ligne trop longue occupe autant de lignes que nécessaire.
/// </summary>
public sealed class EstimatedAnalysisTextMeasurer : IAnalysisTextMeasurer
{
    /// <summary>Largeur d’un caractère de titre (14 px, semi-gras).</summary>
    public const double TitleCharacterWidth = 9;

    /// <summary>Largeur d’un caractère de zone de texte (12 px).</summary>
    public const double BodyCharacterWidth = 7.5;

    /// <summary>Hauteur d’une ligne de titre.</summary>
    public const double TitleLineHeight = 19;

    /// <summary>Hauteur d’une ligne de zone de texte.</summary>
    public const double BodyLineHeight = 16;

    public static EstimatedAnalysisTextMeasurer Instance { get; } = new();

    public double MeasureWidth(string line, AnalysisTextStyle style) => line.Length * CharacterWidth(style);

    public double MeasureHeight(string text, AnalysisTextStyle style, double maxWidth)
    {
        var characterWidth = CharacterWidth(style);
        var available = Math.Max(1, maxWidth);
        var lines = text.Replace("\r\n", "\n").Split('\n')
            .Sum(line => Math.Max(1, (int)Math.Ceiling(line.Length * characterWidth / available)));
        return lines * (style == AnalysisTextStyle.Title ? TitleLineHeight : BodyLineHeight);
    }

    private static double CharacterWidth(AnalysisTextStyle style) =>
        style == AnalysisTextStyle.Title ? TitleCharacterWidth : BodyCharacterWidth;
}
