namespace ArchiViewer.Layout.Recording;

/// <summary>Demande d’enregistrement d’une optimisation, pour la rejouer.</summary>
/// <param name="MaximumFramesPerTrack">Images gardées par piste, au plus (voir <see cref="FrameThinning"/>).</param>
/// <param name="Live">
/// Destinataire facultatif des notes publiées pendant le calcul (courbes en direct). Il peut être appelé depuis
/// plusieurs fils à la fois ; il ne change jamais le résultat.
/// </param>
public sealed record LayoutRecording(int MaximumFramesPerTrack = 60, IProgress<LayoutLivePoint>? Live = null)
{
    /// <summary>Réglages par défaut.</summary>
    public static LayoutRecording Default { get; } = new();
}
