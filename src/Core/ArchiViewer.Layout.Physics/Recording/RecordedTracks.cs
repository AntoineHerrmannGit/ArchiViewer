using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Layout.Physics.Recording;

/// <summary>Pistes d’une optimisation enregistrée, et le destinataire facultatif des notes en direct.</summary>
internal sealed class RecordedTracks(IProgress<LayoutLivePoint>? live) : List<TrackRecorder>
{
    public IProgress<LayoutLivePoint>? Live => live;
}
