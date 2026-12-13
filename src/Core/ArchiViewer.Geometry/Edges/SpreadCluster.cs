using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Extrémités libres écartées le long d’un côté d’une forme : la place <c>Positions[i]</c> (distance au point
/// attracteur, le long de <see cref="Tangent"/>) revient à l’extrémité <c>Order[i]</c>. Le dénouage change l’ordre ;
/// les places restent les mêmes.
/// </summary>
internal sealed class SpreadCluster(DiagramNode node, Vector2D tangent, double[] positions, List<SpreadEnd> order)
{
    public DiagramNode Node { get; } = node;

    public Vector2D Tangent { get; } = tangent;

    public double[] Positions { get; } = positions;

    public List<SpreadEnd> Order { get; set; } = order;

    /// <summary>Décalage du point visé de chaque extrémité, dans l’ordre actuel.</summary>
    public IEnumerable<(SpreadEnd End, Vector2D Offset)> Offsets() =>
        Order.Select((end, index) => (end, Tangent * Positions[index]));
}
