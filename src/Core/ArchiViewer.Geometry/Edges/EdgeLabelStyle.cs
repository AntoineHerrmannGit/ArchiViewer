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
