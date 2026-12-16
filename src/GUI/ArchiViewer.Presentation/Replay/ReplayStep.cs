using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Presentation.Replay;

/// <summary>Une image de la relecture, avec la piste à laquelle elle appartient.</summary>
public sealed record ReplayStep(LayoutTrack Track, LayoutFrame Frame);
