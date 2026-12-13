using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>Poignée d’une extrémité du lien sélectionné, qui la rattache à un autre point ou à une autre forme.</summary>
/// <param name="IsSource">Vrai pour l’extrémité de la source.</param>
/// <param name="Position">Position de l’extrémité dessinée.</param>
public readonly record struct EdgeEndHandle(bool IsSource, Point2D Position);
