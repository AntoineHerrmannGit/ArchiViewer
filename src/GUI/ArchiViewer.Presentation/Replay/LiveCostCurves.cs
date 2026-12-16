using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Recording;
using ArchiViewer.Presentation.Infrastructure;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Replay;

/// <summary>
/// Courbes en direct pendant une optimisation : reçoit les notes publiées par le moteur (depuis plusieurs fils) et,
/// à intervalle régulier sur le fil de l’interface, refait le graphique avec toutes les pistes cochées. Les échelles
/// s’ajustent au fil du calcul ; la relecture, après coup, montre l’enregistrement complet.
/// </summary>
public sealed class LiveCostCurves : ObservableObject, IProgress<LayoutLivePoint>, IDisposable
{
    /// <summary>Intervalle entre deux mises à jour du graphique.</summary>
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromMilliseconds(250);

    /// <summary>Les images en direct ne portent pas de disposition : seule la note compte.</summary>
    private static readonly IReadOnlyDictionary<Guid, Point2D> NoPositions = new Dictionary<Guid, Point2D>();

    private readonly object _gate = new();
    private readonly List<(LayoutLivePoint First, List<LayoutFrame> Frames)> _tracks = [];
    private readonly Dictionary<string, int> _index = [];
    private readonly IUiTimer _timer;
    private bool _changed;
    private CostChartViewModel? _chart;

    public LiveCostCurves(IUiTimerFactory timers)
    {
        ArgumentNullException.ThrowIfNull(timers);
        _timer = timers.Create(RefreshInterval);
        _timer.Tick += OnTick;
        _timer.Restart();
    }

    /// <summary>Graphique des notes reçues jusqu’ici, ou null avant la première.</summary>
    public CostChartViewModel? Chart
    {
        get => _chart;
        private set
        {
            if (SetProperty(ref _chart, value))
                OnPropertyChanged(nameof(HasChart));
        }
    }

    public bool HasChart => _chart is not null;

    /// <summary>Reçoit une note du moteur ; appelable depuis n’importe quel fil.</summary>
    public void Report(LayoutLivePoint value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var frame = new LayoutFrame(value.Iteration, string.Empty, NoPositions, value.Cost);
        lock (_gate)
        {
            if (_index.TryGetValue(value.TrackId, out var position))
            {
                _tracks[position].Frames.Add(frame);
            }
            else
            {
                _index[value.TrackId] = _tracks.Count;
                _tracks.Add((value, [frame]));
            }
            _changed = true;
        }
    }

    /// <summary>Refait le graphique si de nouvelles notes sont arrivées.</summary>
    public void Refresh()
    {
        LayoutTrace trace;
        lock (_gate)
        {
            if (!_changed)
                return;
            _changed = false;
            // Ordre stable : la phase, puis le rang de la piste dans son identifiant (« depart-2 » avant « depart-10 »).
            trace = new LayoutTrace(
                _tracks
                    .OrderBy(track => track.First.Kind)
                    .ThenBy(track => track.First.TrackId.Length)
                    .ThenBy(track => track.First.TrackId, StringComparer.Ordinal)
                    .Select(track => new LayoutTrack(
                        track.First.TrackId, track.First.TrackName, track.First.Kind, null, track.Frames.ToList(),
                        track.First.Measure))
                    .ToList(),
                []);
        }
        var chart = new CostChartViewModel(trace);
        foreach (var series in chart.Series)
            series.IsChecked = true;
        Chart = chart;
    }

    public void Dispose()
    {
        _timer.Tick -= OnTick;
        _timer.Stop();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        Refresh();
        _timer.Restart();
    }
}
