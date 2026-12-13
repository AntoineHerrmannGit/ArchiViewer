using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Editing.Text;

/// <summary>
/// Hauteur des formes qui suivent leur contenu : la forme « Texte » (son titre), la note (titre, séparation,
/// zone de texte) et l’icône (logo, titre). Les autres formes gardent leur hauteur.
/// </summary>
public static class TextNodeSizing
{
    /// <summary>Hauteur initiale d’une forme « Texte » avant mesure.</summary>
    public const double InitialHeight = DiagramNodeFactory.TextHeight;

    /// <summary>Marge intérieure de chaque côté d’une forme « Texte ».</summary>
    public const double Padding = 4;

    /// <summary>Recalcule la hauteur d’une forme « Texte », d’une note ou d’une icône ; renvoie vrai si elle a changé.</summary>
    public static bool UpdateHeight(DiagramNode node, INodeTextMeasurer measurer)
    {
        double height;
        if (node.IsText)
        {
            var measured = measurer.MeasureHeight(node.Title, Math.Max(1, node.Width - 2 * Padding));
            height = Math.Ceiling(Math.Max(16, measured) + 2 * Padding);
        }
        else if (node.IsNote)
        {
            var body = Math.Max(NoteLayout.MinimumBodyHeight,
                measurer.MeasureBodyHeight(node.Body, NoteLayout.ContentWidth(node.Width)));
            height = Math.Ceiling(GetNoteBodyTop(node, measurer) + body + NoteLayout.Padding);
        }
        else if (node.IsIcon)
        {
            var title = string.IsNullOrEmpty(node.Title)
                ? 0
                : Math.Max(NoteLayout.MinimumTitleHeight, measurer.MeasureHeight(node.Title, node.Width));
            height = Math.Ceiling(IconLayout.Height(node.Width, title));
        }
        else
        {
            return false;
        }

        if (height == node.Height)
            return false;
        node.Height = height;
        return true;
    }

    /// <summary>Distance entre le haut d’une note et le haut de sa zone de texte (marge, titre, séparation).</summary>
    public static double GetNoteBodyTop(DiagramNode node, INodeTextMeasurer measurer)
    {
        var title = Math.Max(NoteLayout.MinimumTitleHeight,
            measurer.MeasureHeight(node.Title, NoteLayout.TitleWidth(node.Width, node.Icon is not null)));
        return NoteLayout.Padding + title + NoteLayout.SeparatorSpacing;
    }
}
