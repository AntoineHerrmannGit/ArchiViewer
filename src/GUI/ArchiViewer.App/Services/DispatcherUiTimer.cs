using System.Windows.Threading;
using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.App.Services;

/// <summary>Minuterie d’interface adossée à un DispatcherTimer.</summary>
internal sealed class DispatcherUiTimer : IUiTimer
{
    private readonly DispatcherTimer _timer;

    public DispatcherUiTimer(TimeSpan interval)
    {
        _timer = new DispatcherTimer { Interval = interval };
        _timer.Tick += (_, e) => Tick?.Invoke(this, e);
    }

    public event EventHandler? Tick;

    public void Restart()
    {
        _timer.Stop();
        _timer.Start();
    }

    public void Stop() => _timer.Stop();
}
