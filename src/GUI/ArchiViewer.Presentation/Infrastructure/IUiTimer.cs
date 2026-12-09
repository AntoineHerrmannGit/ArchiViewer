namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Minuteur exécuté sur le fil de l’interface.</summary>
public interface IUiTimer
{
    event EventHandler? Tick;

    /// <summary>(Re)démarre le décompte.</summary>
    void Restart();

    void Stop();
}
