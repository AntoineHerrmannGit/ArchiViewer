using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>Trait provisoire d’un lien en cours de création ou d’une extrémité en cours de déplacement.</summary>
/// <param name="From">Point fixe : la source, ou l’autre extrémité du lien.</param>
/// <param name="To">Point qui suit la souris, aimanté par un point d’attache proche.</param>
public readonly record struct LinePreview(Point2D From, Point2D To);
