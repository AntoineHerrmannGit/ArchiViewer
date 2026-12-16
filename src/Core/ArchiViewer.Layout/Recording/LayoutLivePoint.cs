namespace ArchiViewer.Layout.Recording;

/// <summary>
/// Note publiée pendant le calcul, pour suivre les courbes en direct : une disposition gardée par une piste. Elle ne
/// sert qu’à l’affichage ; l’enregistrement complet (<see cref="LayoutTrace"/>) arrive avec le résultat.
/// </summary>
/// <param name="TrackId">Identifiant de la piste (le même que dans <see cref="LayoutTrace"/>).</param>
/// <param name="TrackName">Nom de la piste.</param>
/// <param name="Kind">Phase de la piste.</param>
/// <param name="Measure">Mesure de la note, si le moteur en emploie plusieurs.</param>
/// <param name="Iteration">Itération, depuis le début de l’optimisation.</param>
/// <param name="Cost">Note de la disposition.</param>
public sealed record LayoutLivePoint(
    string TrackId, string TrackName, LayoutTrackKind Kind, string? Measure, int Iteration, LayoutCost Cost);
