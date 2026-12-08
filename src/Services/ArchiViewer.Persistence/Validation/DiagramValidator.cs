using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Persistence.Validation;

/// <summary>
/// Validation stricte du format : identifiants uniques, énumérations définies, nombres finis,
/// coordonnées positives, paires de décalages cohérentes, groupes d’au moins deux formes,
/// liens multi-cibles sans doublon ni retour sur la source, décalages de libellé bornés.
/// </summary>
public sealed class DiagramValidator : IDiagramValidator
{
    public const string InvalidDocumentMessage =
        "Le fichier ne contient pas un diagramme ArchiViewer valide ou utilise une version non prise en charge.";
    public const string InvalidNodeMessage = "Le diagramme contient une forme invalide.";
    public const string InvalidGroupMessage = "Le diagramme contient un groupe invalide.";
    public const string InvalidEdgeMessage = "Le diagramme contient un lien invalide.";

    public void Validate(DiagramDocument document)
    {
        if (document is null || document.Version != DiagramDocument.CurrentVersion ||
            string.IsNullOrWhiteSpace(document.Title) || document.Nodes is null || document.Edges is null)
        {
            throw new InvalidDataException(InvalidDocumentMessage);
        }

        var nodeIds = new HashSet<Guid>();
        foreach (var node in document.Nodes)
        {
            if (node is null || node.Id == Guid.Empty || !nodeIds.Add(node.Id) || !IsValidNode(node))
                throw new InvalidDataException(InvalidNodeMessage);
        }

        if (document.Nodes
            .Where(node => node.GroupId is not null)
            .GroupBy(node => node.GroupId)
            .Any(group => group.Key == Guid.Empty || group.Count() < 2))
        {
            throw new InvalidDataException(InvalidGroupMessage);
        }

        var edgeIds = new HashSet<Guid>();
        foreach (var edge in document.Edges)
        {
            if (edge is null || edge.Id == Guid.Empty || !edgeIds.Add(edge.Id) || !IsValidEdge(edge, nodeIds))
                throw new InvalidDataException(InvalidEdgeMessage);
        }
    }

    private static bool IsValidNode(DiagramNode node) =>
        node.Title is not null &&
        Enum.IsDefined(node.Shape) && Enum.IsDefined(node.FillColor) &&
        IsValidTextColor(node.TextColor) &&
        Enum.IsDefined(node.BorderColor) && Enum.IsDefined(node.BorderStyle) &&
        Enum.IsDefined(node.Filling) &&
        double.IsFinite(node.X) && double.IsFinite(node.Y) &&
        double.IsFinite(node.Width) && double.IsFinite(node.Height) &&
        node.X >= 0 && node.Y >= 0 && node.Width > 0 && node.Height > 0 &&
        IsValidLayerOrder(node.LayerOrder) &&
        node.BorderThickness >= 1;

    /// <summary>Couleur de texte absente (couleur du thème), ou définie et non transparente.</summary>
    private static bool IsValidTextColor(ColorEnum? textColor) =>
        textColor is not { } color || (Enum.IsDefined(color) && color != ColorEnum.Transparent);

    private static bool IsValidEdge(DiagramEdge edge, HashSet<Guid> nodeIds)
    {
        var targetIds = edge.GetTargetIds().ToArray();
        return nodeIds.Contains(edge.SourceId) &&
               targetIds.All(nodeIds.Contains) &&
               targetIds.Distinct().Count() == targetIds.Length &&
               !(targetIds.Length > 1 && targetIds.Contains(edge.SourceId)) &&
               Enum.IsDefined(edge.Direction) && Enum.IsDefined(edge.Routing) &&
               Enum.IsDefined(edge.StrokeColor) && Enum.IsDefined(edge.StrokeStyle) &&
               IsValidLayerOrder(edge.LayerOrder) &&
               IsValidOffsetPair(edge.Control1OffsetX, edge.Control1OffsetY) &&
               IsValidOffsetPair(edge.Control2OffsetX, edge.Control2OffsetY) &&
               IsValidOffsetPair(edge.SplinePointOffsetX, edge.SplinePointOffsetY) &&
               IsValidOffsetPair(edge.ManhattanPointOffsetX, edge.ManhattanPointOffsetY) &&
               double.IsFinite(edge.LabelOffsetAlong) &&
               Math.Abs(edge.LabelOffsetAlong) <= DiagramEdge.MaximumLabelAlongOffset &&
               double.IsFinite(edge.LabelOffsetPerpendicular) &&
               Math.Abs(edge.LabelOffsetPerpendicular) <= DiagramEdge.MaximumLabelPerpendicularOffset &&
               edge.ManhattanBendCount is 1 or 2;
    }

    private static bool IsValidLayerOrder(int layerOrder) => layerOrder >= 0 && layerOrder <= int.MaxValue / 2;

    /// <summary>Les deux décalages sont absents, ou présents et finis.</summary>
    private static bool IsValidOffsetPair(double? x, double? y) =>
        x.HasValue == y.HasValue &&
        (x is not { } valueX || double.IsFinite(valueX)) &&
        (y is not { } valueY || double.IsFinite(valueY));
}
