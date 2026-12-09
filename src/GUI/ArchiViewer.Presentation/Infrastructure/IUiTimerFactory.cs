namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Fabrique de minuteurs de l’interface.</summary>
public interface IUiTimerFactory
{
    /// <summary>Minuteur à déclenchement unique après <paramref name="interval"/>.</summary>
    IUiTimer Create(TimeSpan interval);
}
