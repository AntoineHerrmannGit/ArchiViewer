using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Simulation;

/// <summary>
/// Finition : écarte les formes encore trop proches (écart inférieur à <see cref="PhysicsLayoutOptions.MinimumGap"/>),
/// en déplaçant chaque paire le long de l’axe où il manque le moins de place, chacune de la moitié du manque.
/// C’est le plus petit déplacement qui sépare deux rectangles ; on répète jusqu’à ce qu’aucune paire ne soit trop proche.
/// <para>
/// Avec le vrai tracé des liens, les libellés sont ensuite dégagés de la même façon (écart
/// <see cref="PhysicsLayoutOptions.LabelClearance"/>) : une forme posée sur le libellé d’un lien qui ne la concerne
/// pas est poussée hors du libellé ; si c’est une extrémité du lien, les deux extrémités s’écartent, ce qui éloigne
/// le libellé, placé vers le milieu. Les tracés sont recalculés et les deux étapes répétées tant que l’une bouge.
/// </para>
/// </summary>
internal static class OverlapRemover
{
    public const int MaximumSweeps = 200;

    /// <summary>Nombre maximal d’alternances « formes, puis libellés ».</summary>
    /// <remarks>
    /// Dans une zone encombrée, une forme sortie d’un libellé peut en heurter une autre qui la renvoie : on s’arrête
    /// alors, et la note (où un libellé sur une forme est une faute prioritaire) écarte la disposition.
    /// </remarks>
    public const int MaximumLabelRounds = 8;

    /// <summary>Marge ajoutée au dégagement d’un libellé (pixels).</summary>
    public const double LabelOvershoot = 1;

    /// <returns>Vrai si toutes les paires (et tous les libellés, avec <paramref name="routes"/>) sont assez écartés à la fin.</returns>
    public static bool Apply(LayoutModel model, PhysicsLayoutOptions options, Func<LinkRoutes>? routes = null)
    {
        for (var round = 0; round < MaximumLabelRounds; round++)
        {
            var separated = SeparateShapes(model, options);
            if (routes is null)
                return separated;
            if (!SeparateLabels(model, options, routes()))
                return separated;
        }
        return false;
    }

    private static bool SeparateShapes(LayoutModel model, PhysicsLayoutOptions options)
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

    /// <summary>Une passe sur les libellés qui recouvrent une forme ; renvoie vrai si une forme a bougé.</summary>
    private static bool SeparateLabels(LayoutModel model, PhysicsLayoutOptions options, LinkRoutes routes)
    {
        var rects = Enumerable.Range(0, model.Count).Select(model.GetRect).ToArray();
        var overlaps = LayoutEvaluator.FindLabelOverlaps(model, options, rects, routes.Labels);
        var moved = new HashSet<int>();
        foreach (var (linkIndex, body, _) in overlaps)
        {
            var link = model.Links[linkIndex];
            var owner = model.Owner[body];
            var label = routes.Labels[linkIndex]!.Value;
            var rect = rects[body];
            // Un pixel de plus que l’écart demandé : pousser exactement à l’écart laisserait, à l’arrondi près, le libellé « trop près ».
            var clearance = options.LabelClearance + LabelOvershoot;
            var missingX = Math.Min(label.Right, rect.Right) - Math.Max(label.Left, rect.Left) + clearance;
            var missingY = Math.Min(label.Bottom, rect.Bottom) - Math.Max(label.Top, rect.Top) + clearance;
            if (missingX <= 0 || missingY <= 0)
                continue;

            var source = model.Owner[link.Source];
            var target = model.Owner[link.Target];
            if (owner != source && owner != target)
            {
                // Une forme étrangère au lien : elle sort du libellé par le plus court chemin (une fois par passe).
                if (!moved.Add(owner))
                    continue;
                if (missingX <= missingY)
                    model.CenterX[owner] += (rect.Center.X >= label.Center.X ? 1 : -1) * missingX;
                else
                    model.CenterY[owner] += (rect.Center.Y >= label.Center.Y ? 1 : -1) * missingY;
            }
            else
            {
                // Une extrémité : le lien est trop court pour son libellé ; les extrémités s’écartent selon l’axe du lien.
                if (!moved.Add(source) | !moved.Add(target))
                    continue;
                var dx = model.CenterX[target] - model.CenterX[source];
                var dy = model.CenterY[target] - model.CenterY[source];
                if (Math.Abs(dx) >= Math.Abs(dy))
                {
                    var sign = dx > 0 || (dx == 0 && source < target) ? 1 : -1;
                    model.CenterX[source] -= sign * missingX;
                    model.CenterX[target] += sign * missingX;
                }
                else
                {
                    var sign = dy > 0 ? 1 : -1;
                    model.CenterY[source] -= sign * missingY;
                    model.CenterY[target] += sign * missingY;
                }
            }
        }
        model.SyncSatellites();
        return moved.Count > 0;
    }
}
