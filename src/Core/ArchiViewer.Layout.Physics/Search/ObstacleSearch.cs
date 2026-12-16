using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Simulation;
using ArchiViewer.Layout.Physics.Recording;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Déplacements ciblés : pour chaque lien qui passe encore sous une forme, on essaie de pousser la forme
/// hors du segment en cause, perpendiculairement à lui, juste assez pour laisser la marge de dégagement :
/// d’abord du côté où elle se trouve déjà, puis de l’autre. Comme pour les échanges, le système évolue
/// un peu avant d’être jugé, et le mouvement n’est gardé que s’il améliore la note.
/// </summary>
internal sealed class ObstacleSearch(
    LayoutModel model,
    ForceSimulation simulation,
    LayoutEvaluator evaluator,
    PhysicsLayoutOptions options)
{
    private int _evaluations;

    public LayoutScore Run(LayoutScore current, CancellationToken cancellationToken, TrackRecorder? recorder = null)
    {
        var improved = true;
        while (improved && _evaluations < options.MaximumObstacleEvaluations)
        {
            improved = false;
            foreach (var (_, body, from, to) in evaluator.FindEdgesThroughShapes())
            {
                var owner = model.Owner[body];
                if (SegmentSide.Of(model, body, from, to) is not { } position)
                    continue;
                var (side, distanceToSegment) = (position.Side, Math.Abs(position.SignedDistance));

                // Côté actuel : il manque (demi-épaisseur + dégagement − distance) ; autre côté : on traverse le segment.
                foreach (var (direction, distance) in new[]
                         {
                             (side, position.HalfExtent + options.Margin / 2 - distanceToSegment),
                             (-side, position.HalfExtent + options.Margin / 2 + distanceToSegment)
                         })
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (_evaluations >= options.MaximumObstacleEvaluations)
                        return current;

                    var snapshot = model.Snapshot();
                    var shift = position.Shift(direction, distance);
                    model.MoveBody(owner, shift.X, shift.Y);
                    model.SyncSatellites();
                    simulation.ForgetRoutes();
                    simulation.Run(options.SwapRelaxationIterations, options.RefinementTemperature / 3, options.FinalTemperature, cancellationToken);
                    OverlapRemover.Apply(model, options, simulation.Routes);
                    _evaluations++;
                    recorder?.Advance(1);

                    var score = evaluator.Evaluate();
                    if (score.IsBetterThan(current))
                    {
                        current = score;
                        improved = true;
                        recorder?.Record(model, RecordedStages.Obstacles, current);
                        break;
                    }
                    model.Restore(snapshot);
                }
                if (improved)
                    break;
            }
        }
        return current;
    }
}
