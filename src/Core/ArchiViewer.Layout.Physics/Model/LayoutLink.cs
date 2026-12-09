using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Layout.Physics.Model;

/// <summary>
/// Un lien : sa copie (tracé réinitialisé), l’indice de sa source et celui de sa cible, et la taille du cadre
/// de son libellé (null s’il n’en a pas).
/// </summary>
internal sealed record LayoutLink(DiagramEdge Edge, int Source, int Target, Size2D? LabelSize = null)
{
    /// <summary>Source puis cible (sans doublon).</summary>
    public IEnumerable<int> Ends => Source == Target ? [Source] : [Source, Target];
}
