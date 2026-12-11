namespace ArchiViewer.ShapeLibrary;

/// <summary>Bibliothèques de formes disponibles.</summary>
public interface IShapeLibraryCatalog
{
    /// <summary>Bibliothèques dans l’ordre d’affichage.</summary>
    IReadOnlyList<IShapeLibrary> Libraries { get; }

    /// <summary>Modèle portant cet identifiant, ou null.</summary>
    ShapeTemplate? Find(string templateId);
}
