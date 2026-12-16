using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Layout;

/// <summary>Positions calculées (coin supérieur gauche) ; les formes absentes ne bougent pas.</summary>
/// <param name="NodePositions">Nouvelle position de chaque forme déplacée.</param>
/// <param name="Report">Bilan facultatif du moteur (affiché dans la barre d’état).</param>
/// <param name="EdgeRoutes">
/// Tracés calculés, facultatifs : points de passage orthogonaux de chaque lien, extrémités exclues (elles se
/// raccrochent aux formes). Un lien tracé passe en Manhattan ; un tracé vide : Manhattan automatique.
/// </param>
/// <param name="EdgeAnchors">
/// Points d’attache gardés, facultatifs : ceux des autres liens sont effacés, comme leurs points de passage.
/// </param>
/// <param name="Trace">Enregistrement du calcul, s’il a été demandé et si le moteur sait le faire.</param>
public sealed record LayoutResult(
    IReadOnlyDictionary<Guid, Point2D> NodePositions,
    LayoutReport? Report = null,
    IReadOnlyDictionary<Guid, IReadOnlyList<Point2D>>? EdgeRoutes = null,
    IReadOnlyDictionary<Guid, EdgeAnchorPair>? EdgeAnchors = null,
    LayoutTrace? Trace = null)
{
    /// <summary>
    /// Vérifie que les positions et les tracés concernent des formes et des liens du document, et que leurs points
    /// sont finis et positifs.
    /// </summary>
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

        var edgeIds = document.Edges.Select(edge => edge.Id).ToHashSet();
        foreach (var (edgeId, route) in EdgeRoutes ?? new Dictionary<Guid, IReadOnlyList<Point2D>>())
        {
            if (!edgeIds.Contains(edgeId))
                throw new LayoutException($"La mise en page cite un lien inconnu ({edgeId}).");
            if (route.Any(point => !double.IsFinite(point.X) || !double.IsFinite(point.Y) || point.X < 0 || point.Y < 0))
                throw new LayoutException("La mise en page a produit un tracé invalide.");
        }
    }
}
