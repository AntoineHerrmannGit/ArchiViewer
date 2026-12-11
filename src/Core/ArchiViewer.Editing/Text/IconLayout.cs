namespace ArchiViewer.Editing.Text;

/// <summary>
/// Mise en page d’une icône, commune au calcul de sa hauteur et à son dessin : marge, logo carré centré, espace,
/// titre sur toute la largeur, marge. Le logo grandit avec la largeur de la forme.
/// </summary>
public static class IconLayout
{
    /// <summary>Largeur d’une nouvelle icône.</summary>
    public const double DefaultWidth = 120;

    /// <summary>Marge au-dessus du logo et sous le titre.</summary>
    public const double Padding = 4;

    /// <summary>Espace entre le logo et le titre.</summary>
    public const double TitleSpacing = 6;

    /// <summary>Part de la largeur occupée par le logo.</summary>
    public const double LogoWidthRatio = 0.55;

    /// <summary>Épaisseur du trait du logo, dans la boîte de 24 × 24.</summary>
    public const double StrokeThickness = 1.8;

    /// <summary>Côté du logo.</summary>
    public static double LogoSize(double nodeWidth) => Math.Max(16, nodeWidth * LogoWidthRatio);

    /// <summary>Distance entre le haut de la forme et le haut du titre.</summary>
    public static double TitleTop(double nodeWidth) => Padding + LogoSize(nodeWidth) + TitleSpacing;

    /// <summary>Hauteur de l’icône pour une hauteur de titre donnée (0 sans titre).</summary>
    public static double Height(double nodeWidth, double titleHeight) =>
        titleHeight > 0 ? TitleTop(nodeWidth) + titleHeight + Padding : Padding + LogoSize(nodeWidth) + Padding;
}
