namespace ArchiViewer.Layout;

/// <summary>
/// Avancement d’une mise en page, publié par le moteur pendant le calcul. La fraction mesure le travail effectué
/// (elle ne décroît jamais et vaut 1 à la fin) ; les défauts montrent comment l’erreur diminue.
/// </summary>
/// <param name="Fraction">Part du travail effectuée, de 0 à 1.</param>
/// <param name="Initial">Défauts de la disposition de départ, si le moteur les mesure.</param>
/// <param name="Best">Défauts de la meilleure disposition trouvée jusqu’ici, si le moteur les mesure.</param>
public sealed record LayoutProgress(double Fraction, LayoutFaults? Initial = null, LayoutFaults? Best = null);
