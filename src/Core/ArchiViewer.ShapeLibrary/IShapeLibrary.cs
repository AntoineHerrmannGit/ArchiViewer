namespace ArchiViewer.ShapeLibrary;

/// <summary>
/// Bibliothèque de formes (point d’extension) : en enregistrer une par
/// <see cref="ShapeLibraryServiceCollectionExtensions.AddShapeLibrary{TLibrary}"/> l’ajoute à la boîte à outils.
/// </summary>
public interface IShapeLibrary
{
    /// <summary>Identifiant stable, par exemple « infrastructure ».</summary>
    string Id { get; }

    /// <summary>Nom affiché, par exemple « Infrastructure ».</summary>
    string Name { get; }

    /// <summary>Ordre d’apparition dans la boîte à outils.</summary>
    int Order { get; }

    IReadOnlyList<ShapeTemplate> Templates { get; }
}
