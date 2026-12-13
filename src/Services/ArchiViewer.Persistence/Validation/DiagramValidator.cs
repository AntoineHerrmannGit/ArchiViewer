using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Persistence.Validation;

/// <summary>
/// Validation stricte du format : identifiants uniques, énumérations définies, nombres finis,
/// coordonnées positives, paires de décalages cohérentes, groupes d’au moins deux formes,
/// liens entre formes existantes, décalages de libellé bornés, points de passage positifs. Un diagramme de
/// dépendances ne contient aucune dépendance circulaire.
/// </summary>
public sealed class DiagramValidator : IDiagramValidator
{
    public const string InvalidDocumentMessage =
        "Le fichier ne contient pas un diagramme ArchiViewer valide.";
    public const string InvalidNodeMessage = "Le diagramme contient une forme invalide.";
    public const string InvalidGroupMessage = "Le diagramme contient un groupe invalide.";
    public const string InvalidEdgeMessage = "Le diagramme contient un lien invalide.";
    public const string DependencyCycleMessage = "Le diagramme de dépendances contient une dépendance circulaire : {0}.";

    public void Validate(DiagramDocument document)
    {
        if (document is null || string.IsNullOrWhiteSpace(document.Title) || !Enum.IsDefined(document.Kind) ||
            document.Nodes is null || document.Edges is null)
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

        if (document.Kind == DiagramKind.Dependencies && DependencyGraph.FindCycle(document) is { } cycle)
            throw new InvalidDataException(string.Format(DependencyCycleMessage, cycle.Description));
    }

    private static bool IsValidNode(DiagramNode node) =>
        node.Title is not null && node.Body is not null &&
        Enum.IsDefined(node.Shape) && Enum.IsDefined(node.FillColor) &&
        IsValidTextColor(node.TextColor) &&
        Enum.IsDefined(node.BorderColor) && Enum.IsDefined(node.BorderStyle) &&
        Enum.IsDefined(node.Filling) &&
        double.IsFinite(node.X) && double.IsFinite(node.Y) &&
        double.IsFinite(node.Width) && double.IsFinite(node.Height) &&
        node.X >= 0 && node.Y >= 0 && node.Width > 0 && node.Height > 0 &&
        IsValidLayerOrder(node.LayerOrder) &&
        node.BorderThickness >= 1 &&
        (node.Icon is null ? !node.IsIcon : IconPath.IsValid(node.Icon));

    /// <summary>Couleur de texte absente (couleur du thème), ou définie et non transparente.</summary>
    private static bool IsValidTextColor(ColorEnum? textColor) =>
        textColor is not { } color || (Enum.IsDefined(color) && color != ColorEnum.Transparent);

    private static bool IsValidEdge(DiagramEdge edge, HashSet<Guid> nodeIds) =>
        nodeIds.Contains(edge.SourceId) &&
        nodeIds.Contains(edge.TargetId) &&
        Enum.IsDefined(edge.Direction) && Enum.IsDefined(edge.Routing) &&
        Enum.IsDefined(edge.StrokeColor) && Enum.IsDefined(edge.StrokeStyle) &&
        IsValidLayerOrder(edge.LayerOrder) &&
        double.IsFinite(edge.LabelOffsetAlong) &&
        Math.Abs(edge.LabelOffsetAlong) <= DiagramEdge.MaximumLabelAlongOffset &&
        double.IsFinite(edge.LabelOffsetPerpendicular) &&
        Math.Abs(edge.LabelOffsetPerpendicular) <= DiagramEdge.MaximumLabelPerpendicularOffset &&
        IsValidWaypoints(edge) &&
        IsValidAnchor(edge.SourceAnchor) && IsValidAnchor(edge.TargetAnchor);

    /// <summary>Point d’attache absent, ou côté défini et rang raisonnable.</summary>
    private static bool IsValidAnchor(EdgeAnchor? anchor) =>
        anchor is not { } fixedPoint ||
        Enum.IsDefined(fixedPoint.Side) && Math.Abs(fixedPoint.Slot) <= EdgeAnchor.MaximumSlot;

    /// <summary>
    /// Au plus quatre points, finis et positifs ; aucun pour un lien droit ; en Manhattan, deux points voisins sont
    /// alignés (même abscisse ou même ordonnée).
    /// </summary>
    private static bool IsValidWaypoints(DiagramEdge edge) =>
        edge.Waypoints is { } points &&
        points.Count <= DiagramEdge.MaximumWaypoints &&
        (edge.Routing != EdgeRouting.Straight || points.Count == 0) &&
        points.All(point => double.IsFinite(point.X) && double.IsFinite(point.Y) && point.X >= 0 && point.Y >= 0) &&
        (edge.Routing != EdgeRouting.Manhattan ||
         points.Zip(points.Skip(1)).All(pair => pair.First.X == pair.Second.X || pair.First.Y == pair.Second.Y));

    private static bool IsValidLayerOrder(int layerOrder) => layerOrder >= 0 && layerOrder <= int.MaxValue / 2;
}
