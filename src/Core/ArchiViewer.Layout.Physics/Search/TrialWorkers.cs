using ArchiViewer.Geometry.Edges;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Essais indépendants évalués en parallèle, chacun dans son espace (<see cref="TrialWorker"/>, créés à la demande et
/// réutilisés). Les résultats sont rendus dans l’ordre des essais : la recherche les parcourt comme si elle les avait
/// évalués l’un après l’autre, d’où un résultat identique et déterministe.
/// </summary>
internal sealed class TrialWorkers(LayoutModel model, IEdgeShapeBuilder shapes, PhysicsLayoutOptions options)
{
    private readonly List<TrialWorker> _workers = [];

    /// <summary>Note et instantané de chaque essai, dans l’ordre, chacun partant de <paramref name="start"/>.</summary>
    public (LayoutScore Score, LayoutSnapshot Snapshot)[] Try(
        LayoutSnapshot start, IReadOnlyList<Action<LayoutModel>> moves, CancellationToken cancellationToken)
    {
        while (_workers.Count < moves.Count)
            _workers.Add(new TrialWorker(model, shapes, options));
        var results = new (LayoutScore, LayoutSnapshot)[moves.Count];
        if (moves.Count == 1)
        {
            results[0] = _workers[0].Try(start, moves[0], cancellationToken);
            return results;
        }
        Parallel.For(0, moves.Count, new ParallelOptions { CancellationToken = cancellationToken },
            index => results[index] = _workers[index].Try(start, moves[index], cancellationToken));
        return results;
    }

    /// <summary>Essais évalués à la fois par une recherche qui garde le premier essai qui améliore.</summary>
    public const int BatchSize = 6;

    /// <summary>
    /// Premier essai, dans l’ordre, meilleur que <paramref name="current"/> (null si aucun) : les essais sont évalués
    /// par lots de <see cref="BatchSize"/> en parallèle ; ceux qui suivent le premier meilleur sont ignorés, comme s’ils
    /// n’avaient pas été essayés.
    /// </summary>
    public (int Index, LayoutScore Score, LayoutSnapshot Snapshot)? FirstBetter(
        LayoutSnapshot start, IReadOnlyList<Action<LayoutModel>> moves, LayoutScore current, CancellationToken cancellationToken)
    {
        for (var offset = 0; offset < moves.Count; offset += BatchSize)
        {
            var batch = moves.Skip(offset).Take(BatchSize).ToArray();
            var results = Try(start, batch, cancellationToken);
            for (var index = 0; index < results.Length; index++)
            {
                if (results[index].Score.IsBetterThan(current))
                    return (offset + index, results[index].Score, results[index].Snapshot);
            }
        }
        return null;
    }
}
