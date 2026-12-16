namespace ArchiViewer.Presentation.Replay;

/// <summary>Début d’une phase de l’optimisation sur l’axe des itérations (« Affinage »), en coordonnée réduite.</summary>
/// <param name="X">Début de la phase.</param>
/// <param name="Label">Nom de la phase, suivi de sa mesure si le moteur en emploie plusieurs.</param>
/// <param name="IsMeasureChange">Vrai si les notes de cette phase ne sont pas mesurées comme celles de la précédente.</param>
public sealed record ChartPhase(double X, string Label, bool IsMeasureChange = false);
