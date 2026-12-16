using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Layered.Evaluation;
using ArchiViewer.Layout.Layered.Model;
using ArchiViewer.Layout.Layered.Ordering;
using ArchiViewer.Layout.Layered.Placement;
using ArchiViewer.Layout.Layered.Recording;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Layout.Layered;

/// <summary>
/// Enregistrement d’une optimisation, pour la rejouer : une piste par départ de la réduction des croisements (la
/// disposition actuelle, puis chaque ordre gardé, disposé et tracé comme un candidat), puis la finition du candidat
/// retenu (dénouage des points d’attache, tracés automatiques).
/// </summary>
public sealed partial class LayeredLayoutEngine
{
    private const string FinishId = "finition";
    private const string CurrentStage = "Disposition actuelle";
    private const string RetainedStage = "Ordre retenu";
    private const string UntangledStage = "Points d’attache dénoués";
    private const string ResultStage = "Résultat";

    private static string StartId(int index) => $"depart-{index}";

    /// <summary>Nom d’un départ, dans l’ordre de <see cref="CrossingReduction.Candidates"/>.</summary>
    private static string StartName(int index) => $"Départ {index + 1} : " + index switch
    {
        0 => "ordre du document",
        1 => "positions actuelles",
        _ => $"ordre mélangé {index - 1}",
    };

    private static LayoutCost Cost(QualityMeasure quality) =>
        new(quality.Overlaps, quality.EdgesThroughShapes, quality.Crossings, quality.Crossings);

    /// <summary>
    /// Dispose et trace les ordres gardés de chaque départ (un même ordre n’est tracé qu’une fois), puis ajoute la
    /// finition. Le graphe est réordonné : à n’appeler qu’une fois le résultat calculé.
    /// </summary>
    private LayoutTrace BuildTrace(
        DiagramDocument document, LayeredGraph graph, CrossingReduction reduction, OrderRecorder recorder,
        QualityMeasure before, int retainedStart, IReadOnlyList<RoutedLayout> finish, LayoutRecording recording,
        CancellationToken cancellationToken)
    {
        var current = new LayoutFrame(
            0, CurrentStage, document.Nodes.ToDictionary(node => node.Id, node => new Point2D(node.X, node.Y)), Cost(before));
        var traced = new Dictionary<string, RoutedLayout>();
        var tracks = new List<LayoutTrack>();
        for (var start = 0; start < recorder.Starts.Count; start++)
        {
            var orders = recorder.Starts[start];
            var kept = FrameThinning.Select(
                orders.Select(order => new FrameMark(order.Stage, false)).ToArray(), recording.MaximumFramesPerTrack - 1);
            var frames = new List<LayoutFrame> { current };
            foreach (var recorded in kept.Select(index => orders[index]))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var key = string.Join('|', recorded.Order.Select(rank => string.Join(',', rank)));
                if (!traced.TryGetValue(key, out var layout))
                {
                    reduction.Use(recorded.Order);
                    var placement = ColumnPlacement.Compute(graph, HorizontalPlacement.Compute(graph, options), options);
                    var routed = Route(document, graph, placement);
                    traced[key] = layout = new RoutedLayout(recorded.Stage, routed.Positions, routed.Routes, routed.Quality);
                }
                frames.Add(new LayoutFrame(recorded.Iteration, recorded.Stage, layout.Positions, Cost(layout.Quality), layout.Routes));
            }
            tracks.Add(new LayoutTrack(StartId(start), StartName(start), LayoutTrackKind.Start, null, frames));
        }

        var first = tracks.Max(track => track.Frames[^1].Iteration) + 1;
        tracks.Add(new LayoutTrack(FinishId, "Finition", LayoutTrackKind.Finish, StartId(retainedStart),
            finish.Select((layout, index) => new LayoutFrame(first + index, layout.Stage, layout.Positions, Cost(layout.Quality), layout.Routes))
                .ToArray()));
        return new LayoutTrace(tracks, [StartId(retainedStart), FinishId]);
    }
}
