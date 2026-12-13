using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Editing.Text;

/// <summary>
/// Mise en page d’une note, commune au calcul de sa hauteur et à son dessin :
/// marge intérieure, titre, espace de séparation (avec le trait éventuel en son milieu), zone de texte, marge.
/// </summary>
public static class NoteLayout
{
    /// <summary>Largeur d’une nouvelle note.</summary>
    public const double DefaultWidth = DiagramNodeFactory.NoteWidth;

    /// <summary>Marge intérieure de chaque côté.</summary>
    public const double Padding = 10;

    /// <summary>Taille de la police du titre (celle des titres des autres formes).</summary>
    public const double TitleFontSize = 14;

    /// <summary>Taille de la police de la zone de texte.</summary>
    public const double BodyFontSize = 12;

    /// <summary>Espace vertical entre le titre et la zone de texte ; le trait de séparation est au milieu.</summary>
    public const double SeparatorSpacing = 13;

    /// <summary>Épaisseur du trait de séparation.</summary>
    public const double SeparatorThickness = 1;

    /// <summary>Hauteur minimale d’une ligne de titre, et d’une ligne de texte (zone vide comprise).</summary>
    public const double MinimumTitleHeight = 19;
    public const double MinimumBodyHeight = 16;

    /// <summary>Côté du logo facultatif d’une note (<see cref="DiagramNode.Icon"/>), à gauche du titre.</summary>
    public const double LogoSize = 16;

    /// <summary>Espace entre le logo et le titre.</summary>
    public const double LogoGap = 6;

    /// <summary>Largeur disponible pour le texte.</summary>
    public static double ContentWidth(double nodeWidth) => Math.Max(1, nodeWidth - 2 * Padding);

    /// <summary>Retrait du titre : la place du logo, s’il y en a un.</summary>
    public static double TitleIndent(bool hasLogo) => hasLogo ? LogoSize + LogoGap : 0;

    /// <summary>Largeur disponible pour le titre, logo déduit.</summary>
    public static double TitleWidth(double nodeWidth, bool hasLogo) => Math.Max(1, ContentWidth(nodeWidth) - TitleIndent(hasLogo));

    /// <summary>Haut du logo : centré sur la première ligne du titre.</summary>
    public const double LogoTop = Padding + (MinimumTitleHeight - LogoSize) / 2;
}
