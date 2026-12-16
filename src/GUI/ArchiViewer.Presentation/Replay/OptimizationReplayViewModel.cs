using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Recording;
using ArchiViewer.Presentation.Infrastructure;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Replay;

/// <summary>
/// Lecteur de la relecture d’une optimisation. Il joue une piste choisie (<see cref="Animated"/>) : ses ancêtres
/// d’abord (le départ d’un affinage), puis la piste, puis, si elle mène au résultat, la suite du chemin retenu. Les
/// formes glissent d’une image à la suivante ; le graphique se construit jusqu’à la position courante. Le lecteur ne
/// touche à aucun document : la vue affiche <see cref="Displayed"/>.
/// </summary>
public sealed class OptimizationReplayViewModel : ObservableObject, IDisposable
{
    /// <summary>Intervalle entre deux images de l’animation.</summary>
    public static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(30);

    /// <summary>Durée d’un glissement d’une image à la suivante, à vitesse ×1.</summary>
    public static readonly TimeSpan StepDuration = TimeSpan.FromMilliseconds(400);

    private readonly IReadOnlyDictionary<Guid, Point2D> _before;
    private readonly Vector2D _shift;
    private readonly IUiTimer _timer;
    private IReadOnlyList<ReplayStep> _steps = [];
    private CostSeriesViewModel _animated;
    private double _position;
    private bool _isPlaying;
    private double _speed = 1;

    public OptimizationReplayViewModel(LayoutTrace trace, DiagramDocument before, string engineName, IUiTimerFactory timers)
    {
        ArgumentNullException.ThrowIfNull(trace);
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(timers);
        Trace = trace;
        Title = $"Relecture de l’optimisation : {engineName}";
        Chart = new CostChartViewModel(trace);
        _before = before.Nodes.ToDictionary(node => node.Id, node => new Point2D(node.X, node.Y));

        // Un même décalage pour toutes les images : les coordonnées restent positives sans que le diagramme saute.
        var points = _before.Values.Concat(trace.Tracks.SelectMany(track => track.Frames).SelectMany(frame => frame.Positions.Values)).ToList();
        _shift = new Vector2D(Math.Max(0, -points.Min(point => point.X)), Math.Max(0, -points.Min(point => point.Y)));

        _timer = timers.Create(TickInterval);
        _timer.Tick += OnTick;
        PlayPauseCommand = new RelayCommand(PlayPause);
        FirstCommand = new RelayCommand(() => MoveTo(0));
        PreviousCommand = new RelayCommand(() => MoveTo(Math.Ceiling(_position) - 1));
        NextCommand = new RelayCommand(() => MoveTo(Math.Floor(_position) + 1));
        LastCommand = new RelayCommand(() => MoveTo(_steps.Count - 1));
        CloseCommand = new RelayCommand(() => Closed?.Invoke(this, EventArgs.Empty));
        AnimateCommand = new RelayCommand<CostSeriesViewModel>(series =>
        {
            if (series is not null)
                Animated = series;
        });

        var first = trace.RetainedStart?.Id ?? trace.RetainedPath.LastOrDefault() ?? trace.Tracks[0].Id;
        _animated = Chart.Find(first)!;
        Rebuild(keepIteration: false);
    }

    public LayoutTrace Trace { get; }

    /// <summary>Titre du lecteur (« Relecture de l’optimisation : Disposition physique »).</summary>
    public string Title { get; }

    public CostChartViewModel Chart { get; }

    /// <summary>Images jouées, dans l’ordre.</summary>
    public IReadOnlyList<ReplayStep> Steps => _steps;

    /// <summary>Piste jouée ; la changer garde l’itération courante autant que possible.</summary>
    public CostSeriesViewModel Animated
    {
        get => _animated;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(value, _animated))
                return;
            _animated = value;
            OnPropertyChanged();
            Rebuild(keepIteration: true);
        }
    }

    /// <summary>Position dans les images, de 0 à <c>Steps.Count - 1</c> ; une valeur fractionnaire est entre deux images.</summary>
    public double Position
    {
        get => _position;
        set => MoveTo(value, stop: false);
    }

    /// <summary>Dernière position possible, pour le curseur.</summary>
    public double MaximumPosition => _steps.Count - 1;

    public bool IsPlaying
    {
        get => _isPlaying;
        private set
        {
            if (SetProperty(ref _isPlaying, value))
                OnPropertyChanged(nameof(PlayPauseLabel));
        }
    }

    /// <summary>Libellé du bouton lecture.</summary>
    public string PlayPauseLabel => IsPlaying ? "⏸" : "▶";

    /// <summary>Vitesses proposées.</summary>
    public IReadOnlyList<double> Speeds { get; } = [0.5, 1, 2, 4];

    public double Speed
    {
        get => _speed;
        set => SetProperty(ref _speed, value > 0 ? value : 1);
    }

    /// <summary>Image affichée (la plus proche en arrière pendant un glissement).</summary>
    public ReplayStep Current => _steps[(int)Math.Floor(_position + 1e-9)];

    /// <summary>Piste et étape de l’image (« Départ 2 : … · Relocalisations »).</summary>
    public string StageText => $"{Current.Track.Name} · {Current.Frame.Stage}";

    /// <summary>Note de l’image.</summary>
    public string CostText => CostTexts.Summary(Current.Frame.Cost);

    /// <summary>« Image 3 sur 42 ».</summary>
    public string PositionText => $"Image {(int)Math.Floor(_position + 1e-9) + 1} sur {_steps.Count}";

    /// <summary>Vrai sur la dernière image.</summary>
    public bool IsAtEnd => _position >= _steps.Count - 1 - 1e-9;

    /// <summary>Bilan de la piste jouée, affiché sur la dernière image : retenue ou non, et pourquoi.</summary>
    public string EndMessage => IsAtEnd ? Verdict() : string.Empty;

    /// <summary>Disposition à afficher.</summary>
    public DisplayedLayout Displayed { get; private set; } = new(new Dictionary<Guid, Point2D>(), null);

    public RelayCommand PlayPauseCommand { get; }

    public RelayCommand FirstCommand { get; }

    public RelayCommand PreviousCommand { get; }

    public RelayCommand NextCommand { get; }

    public RelayCommand LastCommand { get; }

    /// <summary>Joue la piste donnée (clic sur son nom dans la légende).</summary>
    public RelayCommand<CostSeriesViewModel> AnimateCommand { get; }

    /// <summary>Ferme le lecteur : la vue revient au diagramme.</summary>
    public RelayCommand CloseCommand { get; }

    /// <summary>La disposition affichée a changé.</summary>
    public event EventHandler? DisplayedChanged;

    /// <summary>L’utilisateur ferme le lecteur.</summary>
    public event EventHandler? Closed;

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= OnTick;
    }

    private void PlayPause()
    {
        if (IsPlaying)
        {
            IsPlaying = false;
            _timer.Stop();
            return;
        }
        if (IsAtEnd)
            MoveTo(0, stop: false);
        IsPlaying = true;
        _timer.Restart();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (!IsPlaying)
            return;
        var next = _position + Speed * TickInterval.TotalMilliseconds / StepDuration.TotalMilliseconds;
        MoveTo(next, stop: false);
        if (IsAtEnd)
            IsPlaying = false;
        else
            _timer.Restart();
    }

    private void MoveTo(double position) => MoveTo(position, stop: true);

    private void MoveTo(double position, bool stop)
    {
        if (stop && IsPlaying)
        {
            IsPlaying = false;
            _timer.Stop();
        }
        _position = Math.Clamp(position, 0, _steps.Count - 1);
        Refresh();
    }

    /// <summary>Reconstruit les images jouées pour <see cref="Animated"/>.</summary>
    private void Rebuild(bool keepIteration)
    {
        var iteration = keepIteration ? Current.Frame.Iteration : 0;
        foreach (var series in Chart.Series)
            series.IsAnimated = ReferenceEquals(series, _animated);
        _animated.IsChecked = true;

        var path = new List<LayoutTrack>();
        for (var track = _animated.Track; track is not null; track = track.ParentId is { } parent ? Trace.Find(parent) : null)
            path.Insert(0, track);
        var retained = Trace.RetainedPath.ToList();
        if (retained.IndexOf(_animated.Id) is >= 0 and var at)
            path.AddRange(retained.Skip(at + 1).Select(id => Trace.Find(id)).OfType<LayoutTrack>());
        _steps = path.SelectMany(track => track.Frames.Select(frame => new ReplayStep(track, frame))).ToList();

        _position = keepIteration
            ? Enumerable.Range(0, _steps.Count).LastOrDefault(index => _steps[index].Frame.Iteration <= iteration)
            : 0;
        OnPropertyChanged(nameof(Steps));
        OnPropertyChanged(nameof(MaximumPosition));
        Refresh();
    }

    private void Refresh()
    {
        var index = (int)Math.Floor(_position + 1e-9);
        var t = _position - index;
        var from = _steps[index].Frame;
        var to = index + 1 < _steps.Count ? _steps[index + 1].Frame : from;
        var eased = t * t * (3 - 2 * t);

        var positions = new Dictionary<Guid, Point2D>(_before.Count);
        foreach (var (id, start) in _before)
        {
            var a = from.Positions.GetValueOrDefault(id, start);
            var b = to.Positions.GetValueOrDefault(id, a);
            positions[id] = new Point2D(a.X + (b.X - a.X) * eased + _shift.X, a.Y + (b.Y - a.Y) * eased + _shift.Y);
        }
        var routes = t < 1e-9 ? Shift(from.EdgeRoutes) : null;
        Displayed = new DisplayedLayout(positions, routes);
        Chart.CurrentX = Chart.X(from.Iteration) + (Chart.X(to.Iteration) - Chart.X(from.Iteration)) * t;

        OnPropertyChanged(nameof(Position));
        OnPropertyChanged(nameof(Current));
        OnPropertyChanged(nameof(StageText));
        OnPropertyChanged(nameof(CostText));
        OnPropertyChanged(nameof(PositionText));
        OnPropertyChanged(nameof(IsAtEnd));
        OnPropertyChanged(nameof(EndMessage));
        OnPropertyChanged(nameof(Displayed));
        DisplayedChanged?.Invoke(this, EventArgs.Empty);
    }

    private IReadOnlyDictionary<Guid, IReadOnlyList<Point2D>>? Shift(IReadOnlyDictionary<Guid, IReadOnlyList<Point2D>>? routes) =>
        routes?.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<Point2D>)pair.Value.Select(point => new Point2D(point.X + _shift.X, point.Y + _shift.Y)).ToList());

    /// <summary>
    /// Bilan de la piste jouée : la disposition retenue, ou ce qui manquait à la piste face à la piste retenue de même
    /// rôle (même mesure : un départ face au départ retenu).
    /// </summary>
    private string Verdict()
    {
        var last = _steps[^1];
        var summary = CostTexts.Summary(last.Frame.Cost);
        if (Trace.IsRetained(last.Track.Id) && last.Track.Kind == LayoutTrackKind.Finish)
        {
            return Trace.RetainedStart is { } start
                ? $"Disposition retenue : {start.Name} ({summary})"
                : $"Aucun départ n’a fait mieux que la disposition actuelle, qui est gardée ({summary})";
        }
        var rival = Trace.RetainedPath.Select(Trace.Find).OfType<LayoutTrack>().FirstOrDefault(track => track.Kind == _animated.Kind);
        return rival is null
            ? $"Non retenu ({summary}) : la disposition actuelle est gardée"
            : $"Non retenu : {summary}, contre {CostTexts.Summary(rival.Frames[^1].Cost)} pour {rival.Name}";
    }
}
