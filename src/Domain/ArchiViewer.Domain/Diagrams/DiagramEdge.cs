using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Domain.Diagrams;

/// <summary>Lien orienté d’une source vers une cible. L’ordre des propriétés fixe l’ordre du JSON.</summary>
public sealed class DiagramEdge
{
    public const double MaximumLabelAlongOffset = 48;
    public const double MaximumLabelPerpendicularOffset = 24;

    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SourceId { get; set; }
    public Guid TargetId { get; set; }

    public string Label { get; set; } = string.Empty;
    public double LabelOffsetAlong { get; set; }
    public double LabelOffsetPerpendicular { get; set; }
    public EdgeDirection Direction { get; set; } = EdgeDirection.Forward;
    public EdgeRouting Routing { get; set; } = EdgeRouting.Straight;
    public ColorEnum StrokeColor { get; set; } = ColorEnum.Gray;
    public LineStyle StrokeStyle { get; set; } = LineStyle.Solid;
    public int LayerOrder { get; set; }
    public double? Control1OffsetX { get; set; }
    public double? Control1OffsetY { get; set; }
    public double? Control2OffsetX { get; set; }
    public double? Control2OffsetY { get; set; }
    public double? SplinePointOffsetX { get; set; }
    public double? SplinePointOffsetY { get; set; }
    public int ManhattanBendCount { get; set; } = 1;
    public double? ManhattanPointOffsetX { get; set; }
    public double? ManhattanPointOffsetY { get; set; }

    /// <summary>
    /// Points de passage d’un tracé Manhattan calculé par une mise en page (coordonnées absolues). Vide : tracé
    /// Manhattan ordinaire, à un ou deux coudes. Les extrémités se raccrochent orthogonalement aux formes.
    /// </summary>
    public List<DiagramPoint> Waypoints { get; set; } = [];

    /// <summary>Vrai si le tracé suit des points de passage.</summary>
    public bool HasWaypoints => Routing == EdgeRouting.Manhattan && Waypoints.Count > 0;

    /// <summary>Efface tous les points de contrôle de spline et de Manhattan, et les points de passage.</summary>
    public void ClearRouteOffsets()
    {
        ClearSplineOffsets();
        ManhattanPointOffsetX = null;
        ManhattanPointOffsetY = null;
        Waypoints = [];
    }

    /// <summary>Efface les points de contrôle de spline.</summary>
    public void ClearSplineOffsets()
    {
        Control1OffsetX = null;
        Control1OffsetY = null;
        Control2OffsetX = null;
        Control2OffsetY = null;
        SplinePointOffsetX = null;
        SplinePointOffsetY = null;
    }

    /// <summary>Copie du lien.</summary>
    public DiagramEdge Clone()
    {
        var clone = (DiagramEdge)MemberwiseClone();
        clone.Waypoints = [.. Waypoints];
        return clone;
    }
}
