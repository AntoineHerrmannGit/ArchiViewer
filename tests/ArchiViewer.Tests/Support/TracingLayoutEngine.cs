using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Tests.Support;

/// <summary>
/// Moteur qui décale toutes les formes de 300 px vers la droite et, sur demande, enregistre deux pistes : un départ
/// (position actuelle, puis +150, puis +300) et la finition (+300). Il publie aussi en direct la note de chaque image
/// du départ, et retient ce que l’interface affichait alors (<see cref="LiveSeen"/>).
/// </summary>
internal sealed class TracingLayoutEngine : ILayoutEngine
{
    public string Id => "trace";
    public string DisplayName => "Moteur enregistré";

    /// <summary>Lu pendant le calcul : vrai si l’onglet montrait alors des courbes en direct.</summary>
    public Func<bool>? LiveProbe { get; set; }

    public bool? LiveSeen { get; private set; }

    public LayoutResult Compute(
        DiagramDocument document,
        CancellationToken cancellationToken = default,
        IProgress<LayoutProgress>? progress = null,
        LayoutRecording? recording = null)
    {
        Dictionary<Guid, Point2D> Shifted(double dx) => document.Nodes.ToDictionary(node => node.Id, node => new Point2D(node.X + dx, node.Y));
        LayoutFrame Frame(int iteration, double dx, int crossings) =>
            new(iteration, "Étape", Shifted(dx), new LayoutCost(0, 0, crossings, crossings * 100));

        var trace = recording is null
            ? null
            : new LayoutTrace(
                [
                    new LayoutTrack("depart-0", "Départ 1 : disposition actuelle", LayoutTrackKind.Start, null,
                        [Frame(0, 0, 2), Frame(5, 150, 1), Frame(10, 300, 0)]),
                    new LayoutTrack("finition", "Finition", LayoutTrackKind.Finish, "depart-0", [Frame(11, 300, 0)]),
                ],
                ["depart-0", "finition"]);
        foreach (var frame in trace?.Tracks[0].Frames ?? [])
            recording!.Live?.Report(new LayoutLivePoint("depart-0", "Départ 1 : disposition actuelle", LayoutTrackKind.Start, null, frame.Iteration, frame.Cost));
        LiveSeen = LiveProbe?.Invoke();
        return new LayoutResult(Shifted(300), new LayoutReport(true, 2, 0, 0, 0), Trace: trace);
    }
}
