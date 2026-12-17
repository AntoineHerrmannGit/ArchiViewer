using ArchiViewer.Layout.Physics.Search;

namespace ArchiViewer.Layout.Physics.Evaluation;

/// <summary>
/// Mesures de la disposition de départ, reprises dans le bilan : note, liens trop près d’une forme et croisements
/// visibles.
/// </summary>
internal sealed record LayoutBaseline(LayoutScore Score, int Near, int VisibleCrossings)
{
    /// <summary>Fautes de départ, pour l’avancement.</summary>
    public LayoutFaults Faults => SearchProgress.Faults(Score);

    public static LayoutBaseline Measure(LayoutEvaluator evaluator)
    {
        var routes = evaluator.BuildRoutes();
        return new(evaluator.Evaluate(routes), evaluator.FindEdgesNearShapes(routes).Count, evaluator.CountVisibleCrossings(routes));
    }

    /// <summary>Bilan d’une optimisation qui ne change rien.</summary>
    public LayoutReport Unchanged() => new(
        false, VisibleCrossings, VisibleCrossings, Score.Overlaps, Score.EdgesThroughShapes,
        Score.Overlaps, Score.EdgesThroughShapes, Near, Near, Score.Superposed, Score.Superposed);
}
