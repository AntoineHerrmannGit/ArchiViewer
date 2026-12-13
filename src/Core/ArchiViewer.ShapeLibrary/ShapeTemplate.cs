using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.ShapeLibrary;

/// <summary>
/// Modèle de forme d’une bibliothèque : une tuile de la boîte à outils (vignette et nom) qui crée une forme. La forme
/// créée est une copie : le diagramme ne dépend pas de la bibliothèque.
/// </summary>
/// <param name="Id">Identifiant stable, unique dans tout le catalogue, par exemple « infrastructure.base-de-donnees ».</param>
/// <param name="Name">Nom affiché dans la bibliothèque, et titre de la forme créée.</param>
/// <param name="IconData">Vignette de la tuile : tracé au trait (syntaxe des chemins SVG, boîte de 24 × 24).</param>
/// <param name="Color">Couleur de la vignette.</param>
/// <param name="Keywords">Mots supplémentaires reconnus par la recherche, séparés par des espaces.</param>
public abstract record ShapeTemplate(
    string Id,
    string Name,
    string IconData,
    ColorEnum Color,
    string Keywords = "")
{
    /// <summary>Nouvelle forme préréglée, sans position (posée par l’appelant) ; l’éditeur calcule sa hauteur.</summary>
    public abstract DiagramNode CreateNode();

    /// <summary>
    /// Vrai si chaque mot de la recherche figure dans le nom ou les mots-clés, ou si la recherche est le début du nom
    /// de la bibliothèque (« infra », « formes de base ») : casse et accents ignorés. Un mot pris au milieu du nom de
    /// la bibliothèque ne suffit pas : « base » ne doit pas lister toutes les « Formes de base ».
    /// </summary>
    public bool Matches(string search, string libraryName)
    {
        var words = SearchText.Words(search).ToArray();
        var haystack = SearchText.Normalize($"{Name} {Keywords}");
        return words.All(haystack.Contains) ||
               SearchText.Normalize(libraryName).StartsWith(string.Join(' ', words), StringComparison.Ordinal);
    }
}
