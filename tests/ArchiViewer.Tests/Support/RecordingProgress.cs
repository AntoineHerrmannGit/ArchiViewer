namespace ArchiViewer.Tests.Support;

/// <summary>Avancement enregistré dans l’ordre de publication, sans changer de fil (contrairement à <see cref="Progress{T}"/>).</summary>
public sealed class RecordingProgress<T> : IProgress<T>
{
    private readonly object _gate = new();
    private readonly List<T> _values = [];

    public IReadOnlyList<T> Values
    {
        get
        {
            lock (_gate)
                return _values.ToList();
        }
    }

    public void Report(T value)
    {
        lock (_gate)
            _values.Add(value);
    }
}
