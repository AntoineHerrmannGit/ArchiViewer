using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.ShapeLibrary;

/// <summary>
/// Modèle de forme d’une bibliothèque : une forme ordinaire préréglée et son icône. L’icône est un tracé vectoriel
/// (syntaxe des chemins SVG, boîte de 24 × 24, dessiné au trait) ; l’interface le convertit en image intégrée à la
/// forme, si bien que le diagramme ne dépend pas de la bibliothèque.
/// </summary>
/// <param name="Id">Identifiant stable, unique dans tout le catalogue, par exemple « infrastructure.base-de-donnees ».</param>
/// <param name="Name">Nom affiché dans la bibliothèque, et titre de la forme créée.</param>
/// <param name="IconData">Tracé de l’icône.</param>
/// <param name="FillColor">Couleur de remplissage de la forme.</param>
/// <param name="BorderColor">Couleur du contour, utilisée aussi pour l’icône.</param>
/// <param name="Keywords">Mots supplémentaires reconnus par la recherche, séparés par des espaces.</param>
public sealed record ShapeTemplate(
    string Id,
    string Name,
    string IconData,
    ColorEnum FillColor,
    ColorEnum BorderColor,
    string Keywords = "")
{
    /// <summary>Largeur de la forme créée.</summary>
    public const double DefaultWidth = 180;

    /// <summary>Hauteur de la forme créée : l’icône occupe le haut, le titre le centre.</summary>
    public const double DefaultHeight = 130;

    public DiagramShapeKind Shape { get; init; } = DiagramShapeKind.Rectangle;

    public double Width { get; init; } = DefaultWidth;

    public double Height { get; init; } = DefaultHeight;

    /// <summary>Forme préréglée, sans image ni position (posées par l’appelant).</summary>
    public DiagramNode CreateNode() => new()
    {
        Title = Name,
        Shape = Shape,
        Width = Width,
        Height = Height,
        FillColor = FillColor,
        BorderColor = BorderColor,
        TextAlignment = DiagramTextAlignment.Center
    };

    /// <summary>Vrai si chaque mot de la recherche figure dans le nom ou les mots-clés (casse et accents ignorés).</summary>
    public bool Matches(string search, string libraryName)
    {
        var haystack = SearchText.Normalize($"{Name} {Keywords} {libraryName}");
        return SearchText.Words(search).All(haystack.Contains);
    }
}
