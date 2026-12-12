using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>Points d’attache proposés sur la forme survolée, et celui qui aimante la souris.</summary>
/// <param name="Points">Points d’attache de la forme.</param>
/// <param name="Highlight">Point d’attache aimanté, ou null si la souris n’est près d’aucun.</param>
public sealed record AnchorHints(IReadOnlyList<Point2D> Points, Point2D? Highlight);
