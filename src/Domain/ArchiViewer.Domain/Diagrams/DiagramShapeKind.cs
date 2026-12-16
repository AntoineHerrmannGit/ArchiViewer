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
    Icon,

    /// <summary>Triangle, pointe en haut.</summary>
    Triangle,

    /// <summary>Hexagone, côtés plats en haut et en bas.</summary>
    Hexagon,

    /// <summary>Octogone, comme le panneau « STOP ».</summary>
    Octagon,

    /// <summary>Parallélogramme : données, entrée et sortie.</summary>
    Parallelogram,

    /// <summary>Cylindre : base de données, stockage.</summary>
    Cylinder,

    /// <summary>Document : bord inférieur ondulé.</summary>
    Document,

    /// <summary>Nuage : Internet, service externe.</summary>
    Cloud
}
