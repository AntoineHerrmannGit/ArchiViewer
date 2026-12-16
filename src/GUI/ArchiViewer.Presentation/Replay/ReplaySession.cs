using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Replay;

/// <summary>
/// Relecture ouverte dans un onglet : le lecteur, et un diagramme à part, chargé avec une copie du diagramme d’avant
/// l’optimisation, qui affiche chaque image par un aperçu sans historique. Le diagramme de l’onglet n’est pas touché.
/// La vue suit le diagramme en entier à chaque image (<see cref="AutoFit"/>) tant que l’utilisateur ne zoome ni ne la
/// déplace.
/// </summary>
public sealed class ReplaySession : ObservableObject, IDisposable
{
    private Vector2D _offset;
    private bool _autoFit = true;

    public ReplaySession(RecordedOptimization recorded, DiagramViewModel diagram, IUiTimerFactory timers)
    {
        ArgumentNullException.ThrowIfNull(recorded);
        ArgumentNullException.ThrowIfNull(diagram);
        Diagram = diagram;
        Player = new OptimizationReplayViewModel(recorded.Trace, recorded.Before, recorded.EngineName, timers);
        diagram.ShowDocument(recorded.Before.Clone());
        diagram.IsViewOnly = true;
        diagram.CanvasShifted += OnCanvasShifted;
        Show();
        Player.DisplayedChanged += OnDisplayedChanged;
    }

    public OptimizationReplayViewModel Player { get; }

    /// <summary>Diagramme de la relecture (une copie, seulement regardée).</summary>
    public DiagramViewModel Diagram { get; }

    /// <summary>
    /// Recadrage continu : à chaque image, la vue montre toutes les formes. Zoomer ou déplacer la vue le coupe ; le
    /// rétablir recadre aussitôt.
    /// </summary>
    public bool AutoFit
    {
        get => _autoFit;
        set
        {
            if (SetProperty(ref _autoFit, value) && value)
                Fit();
        }
    }

    public void Dispose()
    {
        Player.DisplayedChanged -= OnDisplayedChanged;
        Diagram.CanvasShifted -= OnCanvasShifted;
        Player.Dispose();
        Diagram.Release();
    }

    private void OnDisplayedChanged(object? sender, EventArgs e) => Show();

    /// <summary>
    /// Le canevas de la copie s’est agrandi à gauche ou en haut (dézoom, déplacement de la vue) : les images suivantes
    /// sont décalées d’autant, pour que le diagramme ne saute pas.
    /// </summary>
    private void OnCanvasShifted(object? sender, Vector2D shift) => _offset += shift;

    private void Show()
    {
        var displayed = Player.Displayed;
        var positions = displayed.Positions.ToDictionary(pair => pair.Key, pair => pair.Value + _offset);
        var routes = displayed.Routes?.ToDictionary(
            pair => pair.Key, pair => (IReadOnlyList<Point2D>)pair.Value.Select(point => point + _offset).ToList());
        Diagram.Editor.PreviewLayout(positions, routes);
        if (_autoFit)
            Fit();
    }

    private void Fit()
    {
        if (CanvasExtent.GetContentBounds(Diagram.Editor.Document.Nodes) is { } bounds)
            Diagram.RequestShowArea(bounds);
    }
}
