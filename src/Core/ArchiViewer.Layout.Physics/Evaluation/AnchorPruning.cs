using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Evaluation;

/// <summary>
/// Points d’attache fixés par l’utilisateur après l’optimisation : gardés par fidélité au diagramme de départ, sauf
/// s’ils nuisent. Chaque extrémité fixée, dans l’ordre des liens, est essayée en automatique (puis les deux ensemble) ; le point est effacé si
/// cela retire un recouvrement, un lien sous une forme ou un croisement (formes immobiles).
/// </summary>
internal static class AnchorPruning
{
    /// <summary>Efface les points d’attache qui nuisent (sur les copies de liens du modèle) ; renvoie le score obtenu.</summary>
    public static LayoutScore Apply(LayoutModel model, LayoutScore initial, Func<LayoutScore> evaluate)
    {
        var score = initial;
        foreach (var link in model.Links)
        {
            var edge = link.Edge;
            var (source, target) = (edge.SourceAnchor, edge.TargetAnchor);
            if (source is not null)
                TryClear(edge, source, null, ref score, evaluate);
            if (target is not null)
                TryClear(edge, null, target, ref score, evaluate);
            // Les deux points peuvent ne nuire qu’ensemble.
            if (source is not null && target is not null && edge.SourceAnchor is not null && edge.TargetAnchor is not null)
                TryClear(edge, source, target, ref score, evaluate);
        }
        return score;
    }

    /// <summary>Efface les points donnés (non nuls) si cela retire un défaut ; sinon les remet.</summary>
    private static void TryClear(DiagramEdge edge, EdgeAnchor? source, EdgeAnchor? target, ref LayoutScore score, Func<LayoutScore> evaluate)
    {
        if (source is not null)
            edge.SourceAnchor = null;
        if (target is not null)
            edge.TargetAnchor = null;
        var trial = evaluate();
        if (Faults(trial).CompareTo(Faults(score)) < 0)
        {
            score = trial;
            return;
        }
        if (source is not null)
            edge.SourceAnchor = source;
        if (target is not null)
            edge.TargetAnchor = target;
    }

    /// <summary>Points d’attache restants, par lien.</summary>
    public static Dictionary<Guid, EdgeAnchorPair> Kept(LayoutModel model) =>
        model.Links
            .Where(link => link.Edge.HasAnchors)
            .ToDictionary(link => link.Edge.Id, link => new EdgeAnchorPair(link.Edge.SourceAnchor, link.Edge.TargetAnchor));

    private static (int Faults, int Crossings) Faults(LayoutScore score) =>
        (score.Superposed + score.Overlaps + score.EdgesThroughShapes, score.Crossings);
}
