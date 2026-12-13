using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Calcule la forme complète d’un lien.</summary>
public interface IEdgeShapeBuilder
{
    /// <summary>Forme d’un lien seul, sans tenir compte des autres liens de ses formes.</summary>
    /// <param name="edge">Lien à calculer.</param>
    /// <param name="source">Forme source.</param>
    /// <param name="target">Forme cible.</param>
    EdgeShape Build(DiagramEdge edge, DiagramNode source, DiagramNode target);

    /// <summary>Forme d’un lien dont les points visés sont décalés de <paramref name="offsets"/>.</summary>
    EdgeShape Build(DiagramEdge edge, DiagramNode source, DiagramNode target, EdgeEndOffsets offsets);

    /// <summary>
    /// Formes de plusieurs liens à la fois, telles qu’elles sont dessinées : les liens qui arriveraient au même endroit
    /// d’une forme sont écartés les uns des autres. Pour chaque lien, il suffit de fournir tous les liens de ses deux
    /// formes. Null pour un lien dont le tracé est impossible (forme de taille nulle).
    /// </summary>
    IReadOnlyList<EdgeShape?> BuildAll(IReadOnlyList<EdgeLink> links);

    /// <summary>
    /// Comme <see cref="BuildAll"/>, avec ce que le dessin a décidé (ordre des extrémités, chemins choisis). Si
    /// <paramref name="frozen"/> est donné (pendant un geste), il est respecté, sans dénouage ni choix de chemin.
    /// <paramref name="obstacles"/> : formes que les liens ne doivent pas traverser (par défaut, celles des liens).
    /// </summary>
    EdgeArrangement Arrange(IReadOnlyList<EdgeLink> links, EdgeLayoutMemory? frozen = null, IReadOnlyList<DiagramNode>? obstacles = null);

    /// <summary>
    /// Points de passage d’un lien quand sa poignée <paramref name="handle"/> est amenée en <paramref name="point"/>, ou
    /// null. Leur nombre ne change pas.
    /// </summary>
    IReadOnlyList<Point2D>? DragEditHandle(
        DiagramEdge edge, DiagramNode source, DiagramNode target, int handle, Point2D point, EdgeEndOffsets offsets = default);

    /// <summary>
    /// Tracé de recherche de l’optimiseur : proche de la droite entre les centres, plus rapide, sans écartement. La
    /// disposition trouvée avec lui est ensuite affinée avec le tracé dessiné.
    /// </summary>
    IEdgeShapeBuilder SearchShapes { get; }
}
