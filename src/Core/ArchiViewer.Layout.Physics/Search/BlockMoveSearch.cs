using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Recording;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Déplacements de blocs : un groupe ou une famille (matrice d’adjacence) est retourné, tourné ou échangé
/// avec un autre bloc, d’un seul coup. Pièce par pièce, ces mouvements passeraient par des dispositions où
/// les formes se chevauchent : ni les forces ni les échanges de deux formes ne peuvent les faire.
/// Comme ailleurs, chaque essai est suivi d’une courte relaxation, puis gardé seulement s’il améliore la note.
/// </summary>
internal sealed class BlockMoveSearch(
    LayoutModel model,
    TrialWorkers workers,
    LayoutEvaluator evaluator,
    PhysicsLayoutOptions options)
{
    private readonly HashSet<(int Block, int Move, int State)> _tried = [];
    private int _evaluations;

    /// <summary>Blocs : corps mobiles de chaque groupe et de chaque famille (au moins deux, sans doublon).</summary>
    public IReadOnlyList<int[]> Blocks { get; } = FindBlocks(model);

    public static IReadOnlyList<BlockTransform> Transforms { get; } = Enum.GetValues<BlockTransform>();

    public LayoutScore Run(LayoutScore current, CancellationToken cancellationToken, TrackRecorder? recorder = null)
    {
        while (_evaluations < options.MaximumBlockEvaluations)
        {
            // Mouvements à essayer depuis cette disposition (sans ceux déjà essayés depuis elle), dans la limite du
            // budget ; le premier qui améliore est gardé.
            var penalties = Trial.Penalties(model, evaluator);
            var faulty = Enumerable.Range(0, Blocks.Count).Where(block => Blocks[block].Any(body => penalties[body] > 0)).ToArray();
            var fingerprint = model.Fingerprint();
            var moves = Moves(faulty)
                .Where(move => !_tried.Contains((move.Block, move.Move, fingerprint)))
                .Take(options.MaximumBlockEvaluations - _evaluations)
                .ToArray();
            if (moves.Length == 0)
                return current;
            cancellationToken.ThrowIfCancellationRequested();

            var found = workers.FirstBetter(model.Snapshot(), moves.Select(move => move.Apply).ToArray(), current, cancellationToken);
            var tries = found is { } better ? better.Index + 1 : moves.Length;
            for (var index = 0; index < tries; index++)
                _tried.Add((moves[index].Block, moves[index].Move, fingerprint));
            _evaluations += tries;
            recorder?.Advance(tries);
            if (found is not { } kept)
                return current;
            model.Restore(kept.Snapshot);
            current = kept.Score;
            recorder?.Record(model, RecordedStages.Blocks, current);
        }
        return current;
    }

    private IEnumerable<(int Block, int Move, Action<LayoutModel> Apply)> Moves(int[] faulty)
    {
        foreach (var block in faulty)
        {
            foreach (var transform in Transforms)
                yield return (block, (int)transform, trial => Apply(trial, Blocks[block], transform));
        }
        foreach (var block in faulty)
        {
            for (var other = 0; other < Blocks.Count; other++)
            {
                if (other != block && !Blocks[block].Intersect(Blocks[other]).Any())
                    yield return (block, 100 + other, trial => Exchange(trial, Blocks[block], Blocks[other]));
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

    public static IReadOnlyList<int[]> FindBlocks(LayoutModel model)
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
