namespace ArchiViewer.Layout.Recording;

/// <summary>Demande d’enregistrement d’une optimisation, pour la rejouer.</summary>
/// <param name="MaximumFramesPerTrack">Images gardées par piste, au plus (voir <see cref="FrameThinning"/>).</param>
public sealed record LayoutRecording(int MaximumFramesPerTrack = 60)
{
    /// <summary>Réglages par défaut.</summary>
    public static LayoutRecording Default { get; } = new();
}
