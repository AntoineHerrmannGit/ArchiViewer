using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Simulation;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>Transformation d’un bloc autour de son centre.</summary>
internal enum BlockTransform
{
    MirrorHorizontally,
    MirrorVertically,
    RotateQuarter,
    RotateHalf,
    RotateThreeQuarters
}

/// <summary>
/// Déplacements de blocs : un groupe ou une famille (matrice d’adjacence) est retourné, tourné ou échangé
/// avec un autre bloc, d’un seul coup. Pièce par pièce, ces mouvements passeraient par des dispositions où
/// les formes se chevauchent : ni les forces ni les échanges de deux formes ne peuvent les faire.
/// Comme ailleurs, chaque essai est suivi d’une courte relaxation, puis gardé seulement s’il améliore la note.
/// </summary>
internal sealed class BlockMoveSearch(
    LayoutModel model,
    ForceSimulation simulation,
    LayoutEvaluator evaluator,
    PhysicsLayoutOptions options)
{
    private readonly HashSet<(int Block, int Move, int State)> _tried = [];
    private int _evaluations;

    /// <summary>Blocs : corps mobiles de chaque groupe et de chaque famille (au moins deux, sans doublon).</summary>
    public IReadOnlyList<int[]> Blocks { get; } = FindBlocks(model);

    public static IReadOnlyList<BlockTransform> Transforms { get; } = Enum.GetValues<BlockTransform>();

    public LayoutScore Run(LayoutScore current, CancellationToken cancellationToken)
    {
        var improved = true;
        while (improved && _evaluations < options.MaximumBlockEvaluations)
        {
            improved = false;
            var penalties = Trial.Penalties(model, evaluator);
            var faulty = Enumerable.Range(0, Blocks.Count).Where(block => Blocks[block].Any(body => penalties[body] > 0)).ToArray();

            foreach (var (block, move, apply) in Moves(faulty))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_evaluations >= options.MaximumBlockEvaluations)
                    return current;
                if (!_tried.Add((block, move, model.Fingerprint())))
                    continue;

                var snapshot = model.Snapshot();
                apply();
                Trial.Settle(model, simulation, options, cancellationToken);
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
        }
        return current;
    }

    /// <summary>Mouvements à essayer, dans un ordre fixe : transformations des blocs en faute, puis échanges de blocs.</summary>
    private IEnumerable<(int Block, int Move, Action Apply)> Moves(int[] faulty)
    {
        foreach (var block in faulty)
        {
            foreach (var transform in Transforms)
                yield return (block, (int)transform, () => Apply(model, Blocks[block], transform));
        }
        foreach (var block in faulty)
        {
            for (var other = 0; other < Blocks.Count; other++)
            {
                if (other != block && !Blocks[block].Intersect(Blocks[other]).Any())
                    yield return (block, 100 + other, () => Exchange(model, Blocks[block], Blocks[other]));
            }
        }
    }

    /// <summary>Retourne ou tourne un bloc autour du centre de ses formes (les ancrages suivent).</summary>
    public static void Apply(LayoutModel model, IReadOnlyList<int> block, BlockTransform transform)
    {
        var centerX = block.Average(body => model.CenterX[body]);
        var centerY = block.Average(body => model.CenterY[body]);
        foreach (var body in block)
        {
            var x = model.CenterX[body] - centerX;
            var y = model.CenterY[body] - centerY;
            var (newX, newY) = transform switch
            {
                BlockTransform.MirrorHorizontally => (-x, y),
                BlockTransform.MirrorVertically => (x, -y),
                BlockTransform.RotateQuarter => (-y, x),
                BlockTransform.RotateHalf => (-x, -y),
                _ => (y, -x)
            };
            model.MoveBodyTo(body, centerX + newX, centerY + newY);
        }
        model.SyncSatellites();
    }

    /// <summary>Échange les places de deux blocs : chacun glisse d’un bloc à l’autre, sans se déformer.</summary>
    public static void Exchange(LayoutModel model, IReadOnlyList<int> first, IReadOnlyList<int> second)
    {
        var dx = second.Average(body => model.CenterX[body]) - first.Average(body => model.CenterX[body]);
        var dy = second.Average(body => model.CenterY[body]) - first.Average(body => model.CenterY[body]);
        foreach (var body in first)
            model.MoveBody(body, dx, dy);
        foreach (var body in second)
            model.MoveBody(body, -dx, -dy);
        model.SyncSatellites();
    }

    private static IReadOnlyList<int[]> FindBlocks(LayoutModel model)
    {
        var blocks = new List<int[]>();
        void Add(IEnumerable<int> members)
        {
            var movers = members.Select(member => model.Owner[member]).Distinct().Order().ToArray();
            if (movers.Length >= 2 && !blocks.Any(block => block.SequenceEqual(movers)))
                blocks.Add(movers);
        }

        for (var group = 0; group < model.GroupCount; group++)
            Add(Enumerable.Range(0, model.Count).Where(index => model.GroupIndex[index] == group));
        foreach (var family in model.BlockIndex.Where(family => family >= 0).Distinct().Order())
            Add(Enumerable.Range(0, model.Count).Where(index => model.BlockIndex[index] == family));
        return blocks;
    }
}
