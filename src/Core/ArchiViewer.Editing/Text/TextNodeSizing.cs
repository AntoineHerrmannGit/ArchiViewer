using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Editing.Text;

/// <summary>Hauteur des formes « Texte », calculée à partir de leur titre.</summary>
public static class TextNodeSizing
{
    /// <summary>Hauteur initiale d’une forme « Texte » avant mesure.</summary>
    public const double InitialHeight = 24;

    /// <summary>Marge intérieure de chaque côté.</summary>
    public const double Padding = 4;

    /// <summary>Recalcule la hauteur d’une forme « Texte » ; renvoie vrai si elle a changé.</summary>
    public static bool UpdateHeight(DiagramNode node, INodeTextMeasurer measurer)
    {
        if (!node.IsText)
            return false;

        var measured = measurer.MeasureHeight(node.Title, Math.Max(1, node.Width - 2 * Padding));
        var height = Math.Ceiling(Math.Max(16, measured) + 2 * Padding);
        if (height == node.Height)
            return false;

        node.Height = height;
        return true;
    }
}
