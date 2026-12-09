using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.Tests.Support;

/// <summary>Fabrique de minuteries factices, qui garde celles qu’elle a créées.</summary>
public sealed class FakeTimerFactory : IUiTimerFactory
{
    public List<FakeTimer> Timers { get; } = [];

    public IUiTimer Create(TimeSpan interval)
    {
        var timer = new FakeTimer(interval);
        Timers.Add(timer);
        return timer;
    }
}
