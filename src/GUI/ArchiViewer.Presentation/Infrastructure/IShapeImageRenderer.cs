using ArchiViewer.ShapeLibrary;

namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Image intégrée à une forme créée depuis une bibliothèque : l’icône du modèle, rendue en PNG.</summary>
public interface IShapeImageRenderer
{
    /// <summary>
    /// Image de la taille de la forme, fond transparent, icône centrée en haut dans la couleur du contour. Le tableau
    /// renvoyé peut être partagé entre plusieurs formes (il n’est jamais modifié en place).
    /// </summary>
    byte[] Render(ShapeTemplate template);
}
