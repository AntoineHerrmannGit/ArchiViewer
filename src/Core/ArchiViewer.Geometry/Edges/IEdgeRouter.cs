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

    /// <summary>Segments d’un lien à cible unique, à partir de <see cref="SingleTargetRoute.Start"/>.</summary>
    IReadOnlyList<PathSegment2D> BuildSegments(SingleTargetRoute route);

    /// <summary>Point d’ancrage du libellé et tangente unitaire en ce point.</summary>
    (Point2D Position, Vector2D Tangent) GetLabelAnchor(SingleTargetRoute route);

    /// <summary>Points qui orientent la flèche de départ (First) et la flèche d’arrivée (Last).</summary>
    (Point2D First, Point2D Last) GetArrowTangentPoints(SingleTargetRoute route);

    /// <summary>Segments d’un tronc ou d’une branche de lien multi-cibles.</summary>
    IReadOnlyList<PathSegment2D> BuildBranchSegments(BranchRoute branch);

    /// <summary>Points qui orientent les flèches d’un tronc ou d’une branche.</summary>
    (Point2D First, Point2D Last) GetBranchArrowTangentPoints(BranchRoute branch);

    /// <summary>Tangente (non normalisée) à l’arrivée d’un tronc ou d’une branche.</summary>
    Vector2D GetBranchTangentAtEnd(BranchRoute branch);

    /// <summary>Position de la poignée d’édition du tracé, ou null s’il n’en a pas.</summary>
    Point2D? GetEditHandle(SingleTargetRoute route);

    /// <summary>Réglage du tracé quand la poignée est déplacée en <paramref name="point"/>, ou null.</summary>
    EdgeRouteAdjustment? DragEditHandle(SingleTargetRoute route, Point2D point);
}
