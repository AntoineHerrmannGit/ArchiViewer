using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Dernière passe : les liens qui frôlent une forme (à moins de <see cref="PhysicsLayoutOptions.EdgeShapeClearance"/>)
/// en sont écartés. Pour chaque paire (lien, forme), plusieurs mouvements sont essayés, du plus petit au plus grand :
/// la forme écartée du segment juste assez pour laisser la marge, puis d’une demi-marge de plus ; la forme déplacée
/// d’après tous les liens qui la frôlent à la fois (un lien en dessous et un autre à droite, par exemple) ; enfin les
/// extrémités du lien, ensemble puis séparément, déplacées dans l’autre sens (le segment s’éloigne de la forme). Un
/// mouvement n’est gardé que s’il réduit le nombre de liens trop près sans ajouter de chevauchement, de lien sous une
/// forme ni de croisement visible (<see cref="LayoutEvaluator.CountVisibleCrossings"/> : un lien qui frôle une forme
/// cache souvent un croisement avec la flèche qui y arrive) : la marge passe après les croisements. Aucune simulation : seuls les corps déplacés
/// (et leurs satellites) bougent.
/// </summary>
internal static class ClearanceSearch
{
    /// <summary>Pixels ajoutés à la marge pour qu’un écart exactement égal à elle ne soit pas compté trop près.</summary>
    private const double Slack = 2;

    /// <summary>
    /// Applique la passe au modèle ; renvoie la note, le nombre de liens trop près et les croisements visibles à la fin.
    /// </summary>
    public static (LayoutScore Score, int Near, int VisibleCrossings) Apply(
        LayoutModel model, LayoutScore current, Func<LayoutEvaluator> evaluator, PhysicsLayoutOptions options,
        CancellationToken cancellationToken)
    {
        var start = evaluator();
        var near = start.FindEdgesNearShapes();
        var visible = start.CountVisibleCrossings();
        var evaluations = 0;
        var improved = true;
        while (improved && near.Count > 0 && evaluations < options.MaximumClearanceEvaluations)
        {
            improved = false;
            foreach (var moves in near.Select(found => Moves(model, options, near, found)))
            {
                foreach (var move in moves)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (evaluations >= options.MaximumClearanceEvaluations)
                        return (current, near.Count, visible);

                    var snapshot = model.Snapshot();
                    foreach (var (body, shift) in move)
                    {
                        model.CenterX[body] += shift.X;
                        model.CenterY[body] += shift.Y;
                        model.AnchorX[body] += shift.X;
                        model.AnchorY[body] += shift.Y;
                    }
                    model.SyncSatellites();
                    evaluations++;

                    var trial = evaluator();
                    var score = trial.Evaluate();
                    var trialNear = trial.FindEdgesNearShapes();
                    if (score.Overlaps <= current.Overlaps && score.EdgesThroughShapes <= current.EdgesThroughShapes &&
                        trialNear.Count < near.Count && trial.CountVisibleCrossings() is var trialVisible && trialVisible <= visible)
                    {
                        current = score;
                        near = trialNear;
                        visible = trialVisible;
                        improved = true;
                        break;
                    }
                    model.Restore(snapshot);
                }
                if (improved)
                    break;
            }
        }
        return (current, near.Count, visible);
    }

    /// <summary>Mouvements essayés pour une paire (lien, forme) : corps mobiles déplacés et leur déplacement.</summary>
    private static IEnumerable<(int Body, Point2D Shift)[]> Moves(
        LayoutModel model, PhysicsLayoutOptions options, List<(int Link, int Body, Point2D From, Point2D To)> near,
        (int Link, int Body, Point2D From, Point2D To) pair)
    {
        if (Push(model, options, pair) is not { } push)
            yield break;

        var owner = model.Owner[pair.Body];
        yield return [(owner, push)];
        yield return [(owner, Scale(push, options.Margin / 2))];

        // Tous les liens qui frôlent cette forme : la somme des poussées, par axe la plus forte de chaque sens.
        var all = near.Where(other => model.Owner[other.Body] == owner)
            .Select(other => Push(model, options, other))
            .OfType<Point2D>()
            .ToList();
        if (all.Count > 1)
        {
            var combined = new Point2D(
                all.Max(shift => Math.Max(0, shift.X)) + all.Min(shift => Math.Min(0, shift.X)),
                all.Max(shift => Math.Max(0, shift.Y)) + all.Min(shift => Math.Min(0, shift.Y)));
            yield return [(owner, combined)];
        }

        // Le segment s’éloigne : les extrémités du lien bougent dans l’autre sens.
        var link = model.Links[pair.Link];
        var ends = link.Ends.Select(end => model.Owner[end]).Where(end => end != owner).Distinct().ToArray();
        var away = new Point2D(-push.X, -push.Y);
        if (ends.Length > 1)
            yield return ends.Select(end => (end, away)).ToArray();
        foreach (var end in ends)
            yield return [(end, away)];
    }

    /// <summary>
    /// Déplacement de la forme, perpendiculaire au segment et du côté où elle se trouve, juste assez pour laisser la
    /// marge (null si le segment est trop court ou la forme déjà assez loin).
    /// </summary>
    private static Point2D? Push(LayoutModel model, PhysicsLayoutOptions options, (int Link, int Body, Point2D From, Point2D To) pair)
    {
        var (_, body, from, to) = pair;
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 1e-6)
            return null;
        var normalX = -dy / length;
        var normalY = dx / length;
        var signedDistance = (model.CenterX[body] - from.X) * normalX + (model.CenterY[body] - from.Y) * normalY;
        var halfExtent = Math.Abs(normalX) * model.Width[body] / 2 + Math.Abs(normalY) * model.Height[body] / 2;
        var distance = halfExtent + options.EdgeShapeClearance + Slack - Math.Abs(signedDistance);
        if (distance <= 0)
            return null;
        var side = signedDistance >= 0 ? 1 : -1;
        return new Point2D(side * normalX * distance, side * normalY * distance);
    }

    /// <summary>Même direction, allongé de <paramref name="extra"/> pixels.</summary>
    private static Point2D Scale(Point2D shift, double extra)
    {
        var length = Math.Sqrt(shift.X * shift.X + shift.Y * shift.Y);
        return length < 1e-9 ? shift : new Point2D(shift.X * (length + extra) / length, shift.Y * (length + extra) / length);
    }
}
