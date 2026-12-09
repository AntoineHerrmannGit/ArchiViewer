using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.Tests.Support;

/// <summary>Minuterie déclenchée à la main par le test.</summary>
public sealed class FakeTimer(TimeSpan interval) : IUiTimer
{
    public TimeSpan Interval { get; } = interval;
    public bool IsRunning { get; private set; }

    public event EventHandler? Tick;

    public void Restart() => IsRunning = true;

    public void Stop() => IsRunning = false;

    /// <summary>Simule l’écoulement du délai.</summary>
    public void Fire()
    {
        if (IsRunning)
            Tick?.Invoke(this, EventArgs.Empty);
    }
}
