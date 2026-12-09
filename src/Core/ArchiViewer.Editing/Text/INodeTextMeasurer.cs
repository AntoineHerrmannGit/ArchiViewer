namespace ArchiViewer.Editing.Text;

/// <summary>
/// Mesure du texte des formes dont la hauteur suit le contenu, fournie par l’interface graphique (police du
/// diagramme, retour à la ligne automatique).
/// </summary>
public interface INodeTextMeasurer
{
    /// <summary>
    /// Hauteur occupée par un titre (taille <see cref="NoteLayout.TitleFontSize"/>, semi-gras) sur la largeur
    /// <paramref name="width"/> : titre d’une forme « Texte » ou d’une note.
    /// </summary>
    double MeasureHeight(string text, double width);

    /// <summary>Hauteur occupée par la zone de texte d’une note (taille <see cref="NoteLayout.BodyFontSize"/>, normal).</summary>
    double MeasureBodyHeight(string text, double width);
}
