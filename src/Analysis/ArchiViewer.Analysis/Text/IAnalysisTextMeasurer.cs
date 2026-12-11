namespace ArchiViewer.Analysis.Text;

/// <summary>
/// Mesure du texte pour les langages d’analyse : ils dimensionnent leurs formes d’après la place réellement
/// occupée par le texte. Par défaut, une estimation sans interface graphique
/// (<see cref="EstimatedAnalysisTextMeasurer"/>) ; l’application la remplace par une mesure avec la police du
/// diagramme. Les implémentations doivent pouvoir être appelées hors du fil de l’interface : l’analyse tourne en
/// arrière-plan.
/// </summary>
public interface IAnalysisTextMeasurer
{
    /// <summary>Largeur d’une ligne de texte, sans retour à la ligne.</summary>
    double MeasureWidth(string line, AnalysisTextStyle style);

    /// <summary>
    /// Hauteur d’un texte (lignes séparées par « \n ») affiché sur la largeur <paramref name="maxWidth"/>, retours
    /// à la ligne automatiques compris.
    /// </summary>
    double MeasureHeight(string text, AnalysisTextStyle style, double maxWidth);
}
