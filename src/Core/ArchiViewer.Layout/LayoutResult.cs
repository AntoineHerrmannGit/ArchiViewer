using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Layout;

/// <summary>Positions calculées (coin supérieur gauche) ; les formes absentes ne bougent pas.</summary>
/// <param name="NodePositions">Nouvelle position de chaque forme déplacée.</param>
/// <param name="Report">Bilan facultatif du moteur (affiché dans la barre d’état).</param>
public sealed record LayoutResult(IReadOnlyDictionary<Guid, Point2D> NodePositions, LayoutReport? Report = null)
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

/// <summary>Bilan d’une mise en page.</summary>
/// <param name="IsImproved">Faux si aucune disposition meilleure n’a été trouvée (le résultat ne déplace alors rien).</param>
/// <param name="CrossingsBefore">Croisements de liens avant.</param>
/// <param name="CrossingsAfter">Croisements de liens après.</param>
/// <param name="OverlapsAfter">Paires de formes qui se chevauchent encore.</param>
/// <param name="EdgesThroughShapesAfter">Liens qui passent encore sous une forme (paires lien-forme).</param>
/// <param name="OverlapsBefore">Paires de formes qui se chevauchaient avant (0 si le moteur ne le mesure pas).</param>
/// <param name="EdgesThroughShapesBefore">Liens qui passaient sous une forme avant (0 si le moteur ne le mesure pas).</param>
public sealed record LayoutReport(
    bool IsImproved,
    int CrossingsBefore,
    int CrossingsAfter,
    int OverlapsAfter,
    int EdgesThroughShapesAfter,
    int OverlapsBefore = 0,
    int EdgesThroughShapesBefore = 0);
