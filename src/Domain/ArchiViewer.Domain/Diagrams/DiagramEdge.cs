using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Domain.Diagrams;

/// <summary>Lien orienté d’une source vers une cible. L’ordre des propriétés fixe l’ordre du JSON.</summary>
public sealed class DiagramEdge
{
    public const double MaximumLabelAlongOffset = 48;
    public const double MaximumLabelPerpendicularOffset = 24;

    /// <summary>Nombre maximal de points de passage d’un lien.</summary>
    public const int MaximumWaypoints = 4;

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

    /// <summary>
    /// Points de passage réglés, en coordonnées absolues : au plus <see cref="MaximumWaypoints"/>. Vide : tracé
    /// automatique, recalculé à chaque déplacement des formes. Ils viennent de l’utilisateur, qui déplace les points
    /// du tracé automatique sans pouvoir en ajouter ni en retirer, ou d’une mise en page. Un tracé Manhattan les
    /// prend pour coins (extrémités raccrochées à angle droit aux formes) ; une spline passe par eux ; un lien droit
    /// n’en a pas.
    /// </summary>
    public List<DiagramPoint> Waypoints { get; set; } = [];

    /// <summary>Point d’attache fixé à la source ; null : extrémité automatique (écartée des autres liens).</summary>
    public EdgeAnchor? SourceAnchor { get; set; }

    /// <summary>Point d’attache fixé à la cible ; null : extrémité automatique (écartée des autres liens).</summary>
    public EdgeAnchor? TargetAnchor { get; set; }

    /// <summary>Vrai si le tracé suit des points de passage réglés.</summary>
    public bool HasWaypoints => Routing != EdgeRouting.Straight && Waypoints.Count > 0;

    /// <summary>Vrai si une extrémité au moins a un point d’attache fixé.</summary>
    public bool HasAnchors => SourceAnchor is not null || TargetAnchor is not null;

    /// <summary>Revient au tracé automatique : efface les points de passage et les points d’attache.</summary>
    public void ResetRoute()
    {
        Waypoints = [];
        SourceAnchor = null;
        TargetAnchor = null;
    }

    /// <summary>Copie du lien.</summary>
    public DiagramEdge Clone()
    {
        var clone = (DiagramEdge)MemberwiseClone();
        clone.Waypoints = [.. Waypoints];
        return clone;
    }
}
