using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Simulation;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>Outils communs aux recherches : laisser le système se poser après un mouvement, repérer les formes en faute.</summary>
internal static class Trial
{
    /// <summary>
    /// Après un mouvement : les satellites suivent leur porteur, le système évolue un peu (courte relaxation),
    /// puis les chevauchements restants sont supprimés. La disposition peut alors être jugée.
    /// </summary>
    public static void Settle(LayoutModel model, ForceSimulation simulation, PhysicsLayoutOptions options, CancellationToken cancellationToken)
    {
        model.SyncSatellites();
        simulation.ForgetRoutes();
        simulation.Run(options.SwapRelaxationIterations, options.RefinementTemperature / 2, options.FinalTemperature, cancellationToken);
        OverlapRemover.Apply(model, options, simulation.Routes);
    }

    /// <summary>
    /// « Pénalité » de chaque corps mobile : 1 par croisement d’un lien qui le touche, 1 par lien qui le touche et
    /// passe sous une forme ou dont le libellé recouvre une forme, 2 s’il est lui-même traversé par un lien ou
    /// recouvert par un libellé. Les corps sans pénalité sont bien placés.
    /// </summary>
    public static int[] Penalties(LayoutModel model, LayoutEvaluator evaluator)
    {
        var penalties = new int[model.Count];
        evaluator.Evaluate(out var crossings);
        foreach (var (first, second) in crossings)
        {
            foreach (var end in model.Links[first].Ends.Concat(model.Links[second].Ends))
                penalties[model.Owner[end]]++;
        }
        foreach (var (link, body) in evaluator.FindEdgesThroughShapes().Select(found => (found.Link, found.Body))
                     .Concat(evaluator.FindLabelOverlaps().Select(found => (found.Link, found.Body))))
        {
            penalties[model.Owner[body]] += 2;
            foreach (var end in model.Links[link].Ends)
                penalties[model.Owner[end]]++;
        }
        return penalties;
    }

    /// <summary>Corps mobiles en faute, du plus pénalisé au moins pénalisé (à égalité, dans l’ordre des formes).</summary>
    public static int[] PenalizedMovers(LayoutModel model, int[] penalties) =>
        model.Movers.Where(body => penalties[body] > 0).OrderByDescending(body => penalties[body]).ThenBy(body => body).ToArray();
}
