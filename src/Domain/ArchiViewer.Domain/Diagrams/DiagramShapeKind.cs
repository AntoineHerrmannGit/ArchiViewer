namespace ArchiViewer.Domain.Diagrams;

/// <summary>Type de forme d’un nœud du diagramme.</summary>
public enum DiagramShapeKind
{
    Rectangle,
    Ellipse,
    Diamond,
    Text,

    /// <summary>Note : un titre, puis une zone de texte (<see cref="DiagramNode.Body"/>), éventuellement séparés par un trait.</summary>
    Note
}
