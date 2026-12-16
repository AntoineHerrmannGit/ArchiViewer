namespace ArchiViewer.Layout.Recording;

/// <summary>Image candidate, vue par <see cref="FrameThinning"/> avant que sa note ne soit mesurée.</summary>
/// <param name="Stage">Étape du calcul.</param>
/// <param name="IsKey">Vrai si l’image doit être gardée (par exemple : une faute grave vient de disparaître).</param>
public readonly record struct FrameMark(string Stage, bool IsKey);
