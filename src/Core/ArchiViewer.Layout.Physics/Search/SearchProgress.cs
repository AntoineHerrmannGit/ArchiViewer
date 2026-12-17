using ArchiViewer.Layout.Physics.Evaluation;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Avancement commun aux départs calculés en parallèle. Chaque départ compte <c>stepsPerStart</c> étapes (ses tours,
/// puis le recuit) ; un départ qui s’arrête tôt ajoute d’un coup les étapes qu’il saute. Les défauts publiés sont
/// ceux du meilleur départ jusqu’ici. Le suivi ne fait que lire : il ne change pas le résultat.
/// </summary>
internal sealed class SearchProgress(IProgress<LayoutProgress>? progress, int starts, int stepsPerStart, LayoutFaults initial)
{
    private readonly object _gate = new();
    private readonly int _total = Math.Max(1, starts * stepsPerStart);
    private int _done;
    private LayoutFaults? _best;

    /// <summary>Compte <paramref name="steps"/> étapes faites par un départ, dont la meilleure note est <paramref name="score"/>.</summary>
    public void Advance(int steps, LayoutScore score)
    {
        if (progress is null)
            return;

        var faults = Faults(score);
        lock (_gate)
        {
            _done = Math.Min(_total, _done + steps);
            if (_best is null || faults.IsBetterThan(_best))
                _best = faults;
            // Publié sous le verrou : les avancements partent dans l’ordre, la fraction ne recule jamais.
            progress.Report(new LayoutProgress((double)_done / _total, initial, _best));
        }
    }

    public static LayoutFaults Faults(LayoutScore score) => new(score.Overlaps, score.EdgesThroughShapes, score.Crossings, score.Superposed);
}
