using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.App.Services;

/// <summary>Minuteurs sur le fil de l’interface.</summary>
public sealed class DispatcherTimerFactory : IUiTimerFactory
{
    public IUiTimer Create(TimeSpan interval) => new DispatcherUiTimer(interval);
}
