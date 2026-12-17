using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Layout.Physics.Recording;

/// <summary>
/// Enregistreur d’une piste : copie la disposition du modèle aux instants choisis par la recherche et compte les
/// itérations (pas de relaxation, essais évalués). Il ne fait que lire le modèle : le calcul ne change pas. Une piste
/// n’est écrite que par un fil à la fois. Chaque image dont la note est connue est aussi publiée en direct
/// (<paramref name="live"/>, facultatif), notée avec <paramref name="measure"/>.
/// </summary>
internal sealed class TrackRecorder(
    string id, string name, LayoutTrackKind kind, string? parentId, int firstIteration,
    IProgress<LayoutLivePoint>? live = null, string? measure = null)
{
    private readonly List<RecordedFrame> _frames = [];
    private int? _lastFaults;

    public string Id => id;

    public string Name => name;

    public LayoutTrackKind Kind => kind;

    public string? ParentId => parentId;

    /// <summary>Avancement de la piste, en itérations, depuis le début de l’optimisation.</summary>
    public int Iteration { get; private set; } = firstIteration;

    public IReadOnlyList<RecordedFrame> Frames => _frames;

    /// <summary>Compte <paramref name="work"/> itérations de plus.</summary>
    public void Advance(int work) => Iteration += work;

    /// <summary>
    /// Enregistre la disposition actuelle du modèle. La note <paramref name="score"/>, si elle est connue, sert
    /// seulement à repérer les images où le nombre de fautes graves change, toujours gardées.
    /// </summary>
    public void Record(LayoutModel model, string stage, LayoutScore? score = null)
    {
        var faults = score is { } known ? known.Superposed + known.Overlaps + known.EdgesThroughShapes : (int?)null;
        var isKey = faults is { } now && _lastFaults is { } before && now != before;
        if (faults is not null)
            _lastFaults = faults;
        _frames.Add(new RecordedFrame(Iteration, stage, model.Snapshot(), isKey));
        if (live is not null && score is { } note)
            live.Report(new LayoutLivePoint(id, name, kind, measure, Iteration, note.ToCost()));
    }
}
