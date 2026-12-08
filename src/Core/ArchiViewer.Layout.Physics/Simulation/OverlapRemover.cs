using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Simulation;

/// <summary>
/// Finition : écarte les formes encore trop proches (écart inférieur à <see cref="PhysicsLayoutOptions.MinimumGap"/>),
/// en déplaçant chaque paire le long de l’axe où il manque le moins de place, chacune de la moitié du manque.
/// C’est le plus petit déplacement qui sépare deux rectangles ; on répète jusqu’à ce qu’aucune paire ne soit trop proche.
/// </summary>
internal static class OverlapRemover
{
    public const int MaximumSweeps = 200;

    /// <returns>Vrai si toutes les paires sont assez écartées à la fin.</returns>
    public static bool Apply(LayoutModel model, PhysicsLayoutOptions options)
    {
        var gap = options.MinimumGap;
        for (var sweep = 0; sweep < MaximumSweeps; sweep++)
        {
            var moved = false;
            for (var first = 0; first < model.Count; first++)
            {
                for (var second = first + 1; second < model.Count; second++)
                {
                    if (model.MoveTogether(first, second))
                        continue;

                    var a = model.GetRect(first);
                    var b = model.GetRect(second);
                    // Place manquante sur chaque axe pour que les rectangles agrandis de l’écart ne se touchent plus.
                    var missingX = Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left) + gap;
                    var missingY = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top) + gap;
                    if (missingX <= 0 || missingY <= 0)
                        continue;

                    var firstOwner = model.Owner[first];
                    var secondOwner = model.Owner[second];
                    if (missingX <= missingY)
                    {
                        var sign = a.Center.X < b.Center.X || (a.Center.X == b.Center.X && first < second) ? 1 : -1;
                        model.CenterX[firstOwner] -= sign * missingX / 2;
                        model.CenterX[secondOwner] += sign * missingX / 2;
                    }
                    else
                    {
                        var sign = a.Center.Y < b.Center.Y || (a.Center.Y == b.Center.Y && first < second) ? 1 : -1;
                        model.CenterY[firstOwner] -= sign * missingY / 2;
                        model.CenterY[secondOwner] += sign * missingY / 2;
                    }
                    model.SyncSatellites();
                    moved = true;
                }
            }
            if (!moved)
                return true;
        }
        return false;
    }
}
