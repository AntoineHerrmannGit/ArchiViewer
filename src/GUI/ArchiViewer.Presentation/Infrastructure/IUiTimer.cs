namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Minuteur exécuté sur le fil de l’interface.</summary>
public interface IUiTimer
{
    event EventHandler? Tick;

    /// <summary>(Re)démarre le décompte.</summary>
    void Restart();

    void Stop();
}

/// <summary>Fabrique de minuteurs de l’interface.</summary>
public interface IUiTimerFactory
{
    /// <summary>Minuteur à déclenchement unique après <paramref name="interval"/>.</summary>
    IUiTimer Create(TimeSpan interval);
}
