using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Stratégie de tracé d’un lien. Ajouter un tracé revient à implémenter cette interface
/// et à l’enregistrer dans le catalogue des tracés.
/// </summary>
public interface IEdgeRouter
{
    /// <summary>Tracé pris en charge.</summary>
    EdgeRouting Routing { get; }

    /// <summary>
    /// Points de passage du tracé : ceux du lien s’il en a, sinon ceux du tracé automatique, calculés depuis
    /// <see cref="SingleTargetRoute.Start"/> et <see cref="SingleTargetRoute.End"/>.
    /// </summary>
    IReadOnlyList<Point2D> GetWaypoints(SingleTargetRoute route);

    /// <summary>Segments d’un lien à cible unique, à partir de <see cref="SingleTargetRoute.Start"/>.</summary>
    IReadOnlyList<PathSegment2D> BuildSegments(SingleTargetRoute route);

    /// <summary>Poignées d’édition du tracé (aucune pour un lien droit).</summary>
    IReadOnlyList<EdgeEditHandle> GetEditHandles(SingleTargetRoute route);

    /// <summary>
    /// Points de passage du lien quand la poignée <paramref name="handle"/> est amenée en <paramref name="point"/>, ou
    /// null. Leur nombre est celui du tracé actuel : déplacer une poignée n’ajoute ni ne retire de point.
    /// </summary>
    IReadOnlyList<Point2D>? DragEditHandle(SingleTargetRoute route, int handle, Point2D point);
}
