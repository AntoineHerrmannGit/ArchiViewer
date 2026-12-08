using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Layout;

/// <summary>Positions calculées (coin supérieur gauche) ; les formes absentes ne bougent pas.</summary>
public sealed record LayoutResult(IReadOnlyDictionary<Guid, Point2D> NodePositions)
{
    /// <summary>Vérifie que les positions concernent des formes du document et sont finies et positives.</summary>
    /// <exception cref="LayoutException">Le résultat est inutilisable.</exception>
    public void EnsureValidFor(DiagramDocument document)
    {
        var nodeIds = document.Nodes.Select(node => node.Id).ToHashSet();
        foreach (var (nodeId, position) in NodePositions)
        {
            if (!nodeIds.Contains(nodeId))
                throw new LayoutException($"La mise en page cite une forme inconnue ({nodeId}).");
            if (!double.IsFinite(position.X) || !double.IsFinite(position.Y) || position.X < 0 || position.Y < 0)
                throw new LayoutException("La mise en page a produit une position invalide.");
        }
    }
}
