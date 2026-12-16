using ArchiViewer.Layout.Recording;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Replay;

/// <summary>
/// Courbes d’une piste de l’optimisation : les fautes graves en marches, et le coût réduit entre 0 et 1. Les deux
/// courbes partagent la couleur de la piste et l’axe des itérations.
/// </summary>
public sealed class CostSeriesViewModel : ObservableObject
{
    private readonly (double X, double Faults, double Cost)[] _points;
    private bool _isChecked;
    private bool _isAnimated;

    internal CostSeriesViewModel(LayoutTrack track, int colorIndex, bool isRetained, Func<LayoutFrame, (double X, double Faults, double Cost)> place)
    {
        Track = track;
        ColorIndex = colorIndex;
        IsRetained = isRetained;
        _points = track.Frames.Select(place).ToArray();
    }

    public LayoutTrack Track { get; }

    public string Id => Track.Id;

    /// <summary>Nom affiché dans la légende ; ★ marque une piste du chemin retenu.</summary>
    public string Name => IsRetained ? $"★ {Track.Name}" : Track.Name;

    public LayoutTrackKind Kind => Track.Kind;

    /// <summary>Rang de la couleur dans la palette de la vue.</summary>
    public int ColorIndex { get; }

    /// <summary>Vrai si la piste mène au résultat.</summary>
    public bool IsRetained { get; }

    /// <summary>Note de la dernière image (« 0 faute grave, 3 croisements, coût 681 »).</summary>
    public string Summary => CostTexts.Summary(Track.Frames[^1].Cost);

    /// <summary>Courbe affichée.</summary>
    public bool IsChecked
    {
        get => _isChecked;
        set => SetProperty(ref _isChecked, value);
    }

    /// <summary>Vrai si l’animation joue cette piste.</summary>
    public bool IsAnimated
    {
        get => _isAnimated;
        internal set => SetProperty(ref _isAnimated, value);
    }

    /// <summary>Coordonnée réduite de la première image.</summary>
    public double FirstX => _points[0].X;

    /// <summary>Coordonnée réduite de la dernière image.</summary>
    public double LastX => _points[^1].X;

    /// <summary>
    /// Courbe des fautes graves, en marches, jusqu’à <paramref name="untilX"/> : chaque valeur tient jusqu’à l’image
    /// suivante. Si la piste continue au-delà, la dernière valeur est prolongée jusqu’à <paramref name="untilX"/>.
    /// </summary>
    public IReadOnlyList<ChartPoint> FaultPoints(double untilX = 1) => Points(untilX, point => point.Faults, steps: true);

    /// <summary>Courbe du coût réduit, jusqu’à <paramref name="untilX"/>.</summary>
    public IReadOnlyList<ChartPoint> CostPoints(double untilX = 1) => Points(untilX, point => point.Cost, steps: false);

    /// <summary>Image la plus proche de <paramref name="x"/>, parmi celles déjà tracées jusqu’à <paramref name="untilX"/>.</summary>
    public LayoutFrame? FrameNear(double x, double untilX = 1)
    {
        var shown = Enumerable.Range(0, _points.Length).Where(index => _points[index].X <= untilX + 1e-9).ToList();
        return shown.Count == 0 ? null : Track.Frames[shown.MinBy(index => Math.Abs(_points[index].X - x))];
    }

    private List<ChartPoint> Points(double untilX, Func<(double X, double Faults, double Cost), double> value, bool steps)
    {
        var points = new List<ChartPoint>();
        foreach (var point in _points)
        {
            if (point.X > untilX + 1e-9)
            {
                // La piste continue : la courbe s’arrête à la position courante.
                if (points.Count > 0)
                    points.Add(new ChartPoint(untilX, points[^1].Y));
                return points;
            }
            if (steps && points.Count > 0 && points[^1].Y != value(point))
                points.Add(new ChartPoint(point.X, points[^1].Y));
            points.Add(new ChartPoint(point.X, value(point)));
        }
        return points;
    }
}
