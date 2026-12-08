namespace ArchiViewer.Editing.Text;

/// <summary>
/// Mesure du titre d’une forme « Texte », fournie par l’interface graphique :
/// police du diagramme, taille 14, semi-gras, retour à la ligne automatique.
/// </summary>
public interface INodeTextMeasurer
{
    /// <summary>Hauteur occupée par <paramref name="text"/> sur la largeur <paramref name="width"/>.</summary>
    double MeasureHeight(string text, double width);
}
