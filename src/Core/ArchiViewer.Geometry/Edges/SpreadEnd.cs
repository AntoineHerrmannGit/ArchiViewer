using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Une extrémité de lien sur une forme, telle que la voit <see cref="EdgeEndSpreading"/>.</summary>
/// <param name="Link">Indice du lien.</param>
/// <param name="IsSource">Vrai pour l’extrémité de départ.</param>
/// <param name="Point">Extrémité du tracé, sur le contour.</param>
/// <param name="Inward">Direction d’arrivée vers la forme (non normée).</param>
/// <param name="Far">Centre de l’autre forme du lien, qui fixe l’ordre dans un groupe.</param>
/// <param name="Fixed">Vrai si l’extrémité ne peut pas bouger (lien Manhattan aux coins réglés) : les autres l’évitent.</param>
internal readonly record struct SpreadEnd(int Link, bool IsSource, Point2D Point, Vector2D Inward, Point2D Far, bool Fixed = false);
