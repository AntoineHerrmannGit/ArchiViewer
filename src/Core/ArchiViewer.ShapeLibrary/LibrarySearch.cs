namespace ArchiViewer.ShapeLibrary;

/// <summary>
/// Recherche dans une bibliothèque : ses modèles trouvés par leur nom ou leurs mots-clés ; à défaut, tous ses modèles
/// si la recherche est le début du nom de la bibliothèque (« infra », « formes de base »). Un mot pris au milieu de ce
/// nom ne suffit pas (« base » ne liste pas toutes les « Formes de base »), et un modèle trouvé directement passe avant
/// le nom (« decision » donne la tuile « Décision », pas toute la bibliothèque « Décisions et pipelines »).
/// </summary>
public static class LibrarySearch
{
    /// <summary>Éléments de la bibliothèque retenus par la recherche, dans leur ordre.</summary>
    public static IReadOnlyList<T> Filter<T>(IReadOnlyList<T> items, Func<T, ShapeTemplate> template, string libraryName, string search)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(template);
        var found = items.Where(item => template(item).Matches(search)).ToArray();
        return found.Length > 0 || !NamesLibrary(search, libraryName) ? found : [.. items];
    }

    /// <summary>Vrai si la recherche, non vide, est le début du nom de la bibliothèque (casse et accents ignorés).</summary>
    public static bool NamesLibrary(string search, string libraryName)
    {
        var words = string.Join(' ', SearchText.Words(search));
        return words.Length > 0 && SearchText.Normalize(libraryName).StartsWith(words, StringComparison.Ordinal);
    }
}
