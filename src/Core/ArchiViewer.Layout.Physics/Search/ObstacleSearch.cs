using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Simulation;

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

    public LayoutScore Run(LayoutScore current, CancellationToken cancellationToken)
    {
        var improved = true;
        while (improved && _evaluations < options.MaximumObstacleEvaluations)
        {
            improved = false;
            foreach (var (_, body, from, to) in evaluator.FindEdgesThroughShapes())
            {
                var owner = model.Owner[body];
                var dx = to.X - from.X;
                var dy = to.Y - from.Y;
                var length = Math.Sqrt(dx * dx + dy * dy);
                if (length < 1e-6)
                    continue;
                var normalX = -dy / length;
                var normalY = dx / length;
                var signedDistance = (model.CenterX[body] - from.X) * normalX + (model.CenterY[body] - from.Y) * normalY;
                var halfExtent = Math.Abs(normalX) * model.Width[body] / 2 + Math.Abs(normalY) * model.Height[body] / 2;
                var side = signedDistance >= 0 ? 1 : -1;

                // Côté actuel : il manque (demi-épaisseur + dégagement − distance) ; autre côté : on traverse le segment.
                foreach (var (direction, distance) in new[]
                         {
                             (side, halfExtent + options.Margin / 2 - Math.Abs(signedDistance)),
                             (-side, halfExtent + options.Margin / 2 + Math.Abs(signedDistance))
                         })
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (_evaluations >= options.MaximumObstacleEvaluations)
                        return current;

                    var snapshot = model.Snapshot();
                    model.CenterX[owner] += direction * normalX * distance;
                    model.CenterY[owner] += direction * normalY * distance;
                    model.AnchorX[owner] += direction * normalX * distance;
                    model.AnchorY[owner] += direction * normalY * distance;
                    model.SyncSatellites();
                    simulation.Run(options.SwapRelaxationIterations, options.RefinementTemperature / 3, options.FinalTemperature, cancellationToken);
                    OverlapRemover.Apply(model, options, simulation.Routes);
                    _evaluations++;

                    var score = evaluator.Evaluate();
                    if (score.IsBetterThan(current))
                    {
                        current = score;
                        improved = true;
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
