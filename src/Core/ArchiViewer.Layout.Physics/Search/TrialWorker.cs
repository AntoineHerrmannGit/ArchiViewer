using ArchiViewer.Geometry.Edges;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Simulation;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Espace d’essai propre à un fil : une copie du modèle, sa simulation et son évaluateur. Un essai part d’un
/// instantané, applique un déplacement, laisse la disposition se stabiliser (<see cref="Trial.Settle"/>) et la note ;
/// son résultat ne dépend que de l’instantané et du déplacement, si bien que plusieurs essais peuvent être évalués en
/// même temps sans changer le résultat de la recherche.
/// </summary>
internal sealed class TrialWorker
{
    private readonly PhysicsLayoutOptions _options;
    private readonly LayoutEvaluator _evaluator;
    private readonly ForceSimulation _simulation;

    public TrialWorker(LayoutModel model, IEdgeShapeBuilder shapes, PhysicsLayoutOptions options)
    {
        Model = model.Clone();
        _options = options;
        _evaluator = new LayoutEvaluator(Model, shapes, options);
        _simulation = new ForceSimulation(Model, options, _evaluator.BuildRoutes);
    }

    public LayoutModel Model { get; }

    /// <summary>Note et instantané de la disposition obtenue en appliquant <paramref name="move"/> à <paramref name="start"/>.</summary>
    public (LayoutScore Score, LayoutSnapshot Snapshot) Try(
        LayoutSnapshot start, Action<LayoutModel> move, CancellationToken cancellationToken)
    {
        Model.Restore(start);
        move(Model);
        Trial.Settle(Model, _simulation, _options, cancellationToken);
        return (_evaluator.Evaluate(), Model.Snapshot());
    }
}
