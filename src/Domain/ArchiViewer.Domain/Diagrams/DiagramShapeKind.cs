namespace ArchiViewer.Domain.Diagrams;

/// <summary>Type de forme d’un nœud du diagramme.</summary>
public enum DiagramShapeKind
{
    Rectangle,
    Ellipse,
    Diamond,
    Text,

    /// <summary>Note : un titre, puis une zone de texte (<see cref="DiagramNode.Body"/>), éventuellement séparés par un trait.</summary>
    Note,

    /// <summary>
    /// Icône : le logo (<see cref="DiagramNode.Icon"/>) est la forme elle-même, sans fond ni contour, avec le titre
    /// dessous. Le logo prend la couleur du contour.
    /// </summary>
    Icon
}
