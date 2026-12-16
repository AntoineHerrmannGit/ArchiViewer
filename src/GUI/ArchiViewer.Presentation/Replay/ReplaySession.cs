using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.Presentation.Replay;

/// <summary>
/// Relecture ouverte dans un onglet : le lecteur, et un diagramme à part, chargé avec une copie du diagramme d’avant
/// l’optimisation, qui affiche chaque image par un aperçu sans historique. Le diagramme de l’onglet n’est pas touché.
/// </summary>
public sealed class ReplaySession : IDisposable
{
    /// <summary>Facteur appliqué au zoom par les boutons − et +.</summary>
    public const double ZoomStep = 1.2;

    public ReplaySession(RecordedOptimization recorded, DiagramViewModel diagram, IUiTimerFactory timers)
    {
        ArgumentNullException.ThrowIfNull(recorded);
        ArgumentNullException.ThrowIfNull(diagram);
        Diagram = diagram;
        Player = new OptimizationReplayViewModel(recorded.Trace, recorded.Before, recorded.EngineName, timers);
        diagram.ShowDocument(recorded.Before.Clone());
        Show();
        diagram.RequestRecenter();
        Player.DisplayedChanged += OnDisplayedChanged;
    }

    public OptimizationReplayViewModel Player { get; }

    /// <summary>Diagramme de la relecture (une copie, en lecture seule dans la vue).</summary>
    public DiagramViewModel Diagram { get; }

    public void ZoomIn() => Diagram.SetZoom(Diagram.Zoom * ZoomStep);

    public void ZoomOut() => Diagram.SetZoom(Diagram.Zoom / ZoomStep);

    public void Dispose()
    {
        Player.DisplayedChanged -= OnDisplayedChanged;
        Player.Dispose();
        Diagram.Release();
    }

    private void OnDisplayedChanged(object? sender, EventArgs e) => Show();

    private void Show() => Diagram.Editor.PreviewLayout(Player.Displayed.Positions, Player.Displayed.Routes);
}
