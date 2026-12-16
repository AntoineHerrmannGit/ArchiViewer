using ArchiViewer.Layout.Recording;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Replay;

/// <summary>
/// Graphique de la relecture d’une optimisation : deux courbes superposées par piste, les fautes graves en marches
/// (en haut) et le coût réduit (en bas), sur l’axe des itérations commun à toutes les pistes. Le coût est ramené entre
/// 0 (le plus bas de toute l’optimisation) et 1 (le plus haut) : les pistes se comparent directement. Les courbes se
/// construisent jusqu’à <see cref="CurrentX"/>, la position du lecteur.
/// </summary>
public sealed class CostChartViewModel : ObservableObject
{
    /// <summary>Départs cochés au départ, en plus du départ retenu : les meilleurs.</summary>
    public const int CheckedStarts = 5;

    private double _currentX = 1;

    public CostChartViewModel(LayoutTrace trace)
    {
        ArgumentNullException.ThrowIfNull(trace);
        Trace = trace;
        var frames = trace.Tracks.SelectMany(track => track.Frames).ToList();
        MaximumIteration = Math.Max(1, frames.Max(frame => frame.Iteration));
        MaximumFaults = Math.Max(1, frames.Max(frame => frame.Cost.SeriousFaults));
        MinimumCost = frames.Min(frame => frame.Cost.Weighted);
        MaximumCost = frames.Max(frame => frame.Cost.Weighted);

        Series = trace.Tracks
            .Select((track, index) => new CostSeriesViewModel(track, index, trace.IsRetained(track.Id), Place))
            .ToList();
        var bestStarts = Series
            .Where(series => series.Kind == LayoutTrackKind.Start && !series.IsRetained)
            .OrderBy(series => series.Track.Frames[^1].Cost.SeriousFaults)
            .ThenBy(series => series.Track.Frames[^1].Cost.Weighted)
            .Take(CheckedStarts)
            .ToHashSet();
        foreach (var series in Series)
            series.IsChecked = series.Kind != LayoutTrackKind.Start || series.IsRetained || bestStarts.Contains(series);

        var phases = new List<ChartPhase>();
        string? previousMeasure = null;
        foreach (var kind in new[] { LayoutTrackKind.Start, LayoutTrackKind.Refinement, LayoutTrackKind.Finish })
        {
            var group = Series.Where(series => series.Kind == kind).ToList();
            if (group.Count == 0)
                continue;
            var measure = group[0].Track.Measure;
            var label = measure is null ? PhaseLabel(kind) : $"{PhaseLabel(kind)} ({measure})";
            phases.Add(new ChartPhase(group.Min(series => series.FirstX), label, phases.Count > 0 && measure != previousMeasure));
            previousMeasure = measure;
        }
        Phases = phases;
    }

    public LayoutTrace Trace { get; }

    /// <summary>Une série par piste, dans l’ordre du moteur.</summary>
    public IReadOnlyList<CostSeriesViewModel> Series { get; }

    /// <summary>Départs, pour la légende à cocher.</summary>
    public IEnumerable<CostSeriesViewModel> Starts => Series.Where(series => series.Kind == LayoutTrackKind.Start);

    /// <summary>Début de chaque phase (départs, affinage, finition).</summary>
    public IReadOnlyList<ChartPhase> Phases { get; }

    /// <summary>Dernière itération de l’optimisation (au moins 1).</summary>
    public int MaximumIteration { get; }

    /// <summary>Haut de l’axe des fautes graves (au moins 1).</summary>
    public int MaximumFaults { get; }

    /// <summary>Coût le plus bas de l’optimisation (0 sur l’axe).</summary>
    public double MinimumCost { get; }

    /// <summary>Coût le plus haut de l’optimisation (1 sur l’axe).</summary>
    public double MaximumCost { get; }

    /// <summary>Position du lecteur, en coordonnée réduite : les courbes sont tracées jusque-là.</summary>
    public double CurrentX
    {
        get => _currentX;
        set => SetProperty(ref _currentX, Math.Clamp(value, 0, 1));
    }

    /// <summary>Coordonnée réduite d’une itération.</summary>
    public double X(int iteration) => (double)iteration / MaximumIteration;

    /// <summary>Coût ramené entre 0 et 1 ; 0 si toutes les images ont le même coût.</summary>
    public double NormalizedCost(double weighted) =>
        MaximumCost - MinimumCost < 1e-9 ? 0 : (weighted - MinimumCost) / (MaximumCost - MinimumCost);

    public CostSeriesViewModel? Find(string id) => Series.FirstOrDefault(series => series.Id == id);

    private (double X, double Faults, double Cost) Place(LayoutFrame frame) =>
        (X(frame.Iteration), (double)frame.Cost.SeriousFaults / MaximumFaults, NormalizedCost(frame.Cost.Weighted));

    private static string PhaseLabel(LayoutTrackKind kind) => kind switch
    {
        LayoutTrackKind.Start => "Départs",
        LayoutTrackKind.Refinement => "Affinage",
        _ => "Finition",
    };
}
