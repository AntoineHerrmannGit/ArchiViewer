using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.ShapeLibrary;

/// <summary>
/// Modèle de forme d’une bibliothèque : une icône (le logo est la forme, le titre est dessous). Le logo est un tracé
/// vectoriel (syntaxe des chemins SVG, boîte de 24 × 24, dessiné au trait), copié dans la forme créée : le diagramme
/// ne dépend pas de la bibliothèque.
/// </summary>
/// <param name="Id">Identifiant stable, unique dans tout le catalogue, par exemple « infrastructure.base-de-donnees ».</param>
/// <param name="Name">Nom affiché dans la bibliothèque, et titre de la forme créée.</param>
/// <param name="IconData">Tracé du logo.</param>
/// <param name="Color">Couleur du logo.</param>
/// <param name="Keywords">Mots supplémentaires reconnus par la recherche, séparés par des espaces.</param>
public sealed record ShapeTemplate(
    string Id,
    string Name,
    string IconData,
    ColorEnum Color,
    string Keywords = "")
{
    /// <summary>Largeur de l’icône créée ; sa hauteur suit le logo et le titre.</summary>
    public const double DefaultWidth = 120;

    /// <summary>Icône préréglée, sans position (posée par l’appelant) ; l’éditeur calcule sa hauteur.</summary>
    public DiagramNode CreateNode() => new()
    {
        Title = Name,
        Shape = DiagramShapeKind.Icon,
        Icon = IconData,
        Width = DefaultWidth,
        FillColor = ColorEnum.Transparent,
        BorderColor = Color,
        TextAlignment = DiagramTextAlignment.Center
    };

    /// <summary>Vrai si chaque mot de la recherche figure dans le nom ou les mots-clés (casse et accents ignorés).</summary>
    public bool Matches(string search, string libraryName)
    {
        var haystack = SearchText.Normalize($"{Name} {Keywords} {libraryName}");
        return SearchText.Words(search).All(haystack.Contains);
    }
}
