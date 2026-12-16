namespace ArchiViewer.Layout.Layered.Recording;

/// <summary>Ordre des étages enregistré pendant la réduction des croisements, avant d’être disposé et tracé.</summary>
/// <param name="Iteration">Avancement du départ : 1 pour l’ordre initial, puis un par passe.</param>
/// <param name="Stage">Étape de la réduction.</param>
/// <param name="Order">Ordre de chaque étage.</param>
internal sealed record RecordedOrder(int Iteration, string Stage, List<List<int>> Order);
