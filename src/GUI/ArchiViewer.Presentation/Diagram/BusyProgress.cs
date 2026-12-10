namespace ArchiViewer.Presentation.Diagram;

/// <summary>Avancement d’un travail en arrière-plan, affiché sous son nom.</summary>
/// <param name="Fraction">Part effectuée, de 0 à 1, ou null si elle est inconnue (barre indéterminée).</param>
/// <param name="Detail">Ligne de détail (par exemple l’évolution des défauts), ou chaîne vide.</param>
public sealed record BusyProgress(double? Fraction, string Detail);
