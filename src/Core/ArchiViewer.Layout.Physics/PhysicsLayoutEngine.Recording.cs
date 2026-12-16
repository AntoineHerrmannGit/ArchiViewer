using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Recording;
using ArchiViewer.Layout.Physics.Starts;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Layout.Physics;

/// <summary>
/// Enregistrement d’une optimisation, pour la rejouer : une piste par départ, par affinage, et la finition. Les images
/// sont notées après le calcul, toutes avec le tracé dessiné, pour que leurs notes se comparent.
/// </summary>
public sealed partial class PhysicsLayoutEngine
{
    private const string FinishId = "finition";

    private static string StartId(int index) => $"depart-{index}";

    private static string RefinementId(int index) => $"affinage-{index}";

    /// <summary>Nom d’un départ, d’après <see cref="StartPlans"/> (les réglages de <see cref="StartVariants"/>, puis les départs globaux).</summary>
    private static string StartName(int index, StartPlan plan) => $"Départ {index + 1} : " + plan.Kind switch
    {
        StartKind.LayeredVertical => "couches verticales",
        StartKind.LayeredHorizontal => "couches horizontales",
        StartKind.FamilyGrid => "grille par familles",
        _ => index switch
        {
            0 => "disposition actuelle",
            1 => "actuelle, espacement × 1,25",
            2 => "actuelle, espacement × 1,5",
            _ => "actuelle, sans familles",
        },
    };

    /// <summary>Nom d’un affinage : la disposition trouvée telle quelle, puis chaque réglage de <see cref="RefinementPlans"/>.</summary>
    private static string RefinementName(int index) => $"Affinage {index + 1} : " + index switch
    {
        0 => "disposition trouvée, telle quelle",
        1 => "réglages de base",
        2 => "espacement × 1,25",
        3 => "espacement × 1,5",
        _ => "sans familles",
    };

    private static TrackRecorder? FinishTrack(List<TrackRecorder>? tracks, string? parentId, int first) =>
        tracks is null ? null : new TrackRecorder(FinishId, "Finition", LayoutTrackKind.Finish, parentId, first);

    /// <summary>Ajoute au résultat l’enregistrement des pistes, s’il a été demandé.</summary>
    private LayoutResult WithTrace(
        LayoutResult result, DiagramDocument document, List<TrackRecorder>? tracks, TrackRecorder? finish,
        IReadOnlyList<string> retained, LayoutRecording? recording, CancellationToken cancellationToken)
    {
        if (tracks is null || finish is null || recording is null)
            return result;
        tracks.Add(finish);
        return result with { Trace = BuildTrace(document, tracks, retained, recording, cancellationToken) };
    }

    /// <summary>
    /// Garde au plus <see cref="LayoutRecording.MaximumFramesPerTrack"/> images par piste, puis note chacune avec le
    /// tracé dessiné, en parallèle (un modèle par fil) ; chaque note ne dépend que de son image.
    /// </summary>
    private LayoutTrace BuildTrace(
        DiagramDocument document, IReadOnlyList<TrackRecorder> tracks, IReadOnlyList<string> retained,
        LayoutRecording recording, CancellationToken cancellationToken)
    {
        var kept = tracks
            .Select(track => FrameThinning
                .Select(track.Frames.Select(frame => new FrameMark(frame.Stage, frame.IsKey)).ToArray(), recording.MaximumFramesPerTrack)
                .Select(index => track.Frames[index])
                .ToArray())
            .ToArray();
        var frames = kept.SelectMany(track => track).ToArray();
        var measured = new LayoutFrame[frames.Length];
        Parallel.For(
            0, frames.Length, new ParallelOptions { CancellationToken = cancellationToken },
            () =>
            {
                var model = LayoutModel.Build(document, labels);
                return (Model: model, Evaluator: new LayoutEvaluator(model, edgeShapes, _options));
            },
            (index, _, local) =>
            {
                var frame = frames[index];
                local.Model.Restore(frame.Snapshot);
                var score = local.Evaluator.Evaluate();
                measured[index] = new LayoutFrame(
                    frame.Iteration, frame.Stage, local.Model.ToRawPositions(),
                    new LayoutCost(score.Overlaps, score.EdgesThroughShapes, score.Crossings, score.Weighted));
                return local;
            },
            _ => { });

        var first = 0;
        var result = new List<LayoutTrack>(tracks.Count);
        for (var index = 0; index < tracks.Count; index++)
        {
            var track = tracks[index];
            var count = kept[index].Length;
            result.Add(new LayoutTrack(track.Id, track.Name, track.Kind, track.ParentId, measured[first..(first + count)]));
            first += count;
        }
        return new LayoutTrace(result, retained);
    }
}
