using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Tests.Support;

/// <summary>Recueille, sans fil d’interface, les notes publiées en direct par un moteur (depuis plusieurs fils).</summary>
public sealed class LivePointCollector : IProgress<LayoutLivePoint>
{
    private readonly List<LayoutLivePoint> _points = [];

    public IReadOnlyList<LayoutLivePoint> Points
    {
        get
        {
            lock (_points)
                return _points.ToList();
        }
    }

    public void Report(LayoutLivePoint value)
    {
        lock (_points)
            _points.Add(value);
    }
}
