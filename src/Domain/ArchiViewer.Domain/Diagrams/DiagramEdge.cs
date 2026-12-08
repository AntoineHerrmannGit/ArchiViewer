using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Domain.Diagrams;

/// <summary>Lien orienté d’une source vers une ou plusieurs cibles. L’ordre des propriétés fixe l’ordre du JSON.</summary>
public sealed class DiagramEdge
{
    public const double MaximumLabelAlongOffset = 48;
    public const double MaximumLabelPerpendicularOffset = 24;

    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SourceId { get; set; }
    public Guid TargetId { get; set; }

    /// <summary>Cibles supplémentaires d’un lien multi-cibles ; absent du JSON quand il vaut null.</summary>
    public List<Guid>? AdditionalTargetIds { get; set; }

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

    /// <summary>Vrai pour un lien multi-cibles (non sérialisé).</summary>
    public bool HasMultipleTargets => AdditionalTargetIds is { Count: > 0 };

    /// <summary>Cible principale puis cibles supplémentaires.</summary>
    public IEnumerable<Guid> GetTargetIds()
    {
        yield return TargetId;
        if (AdditionalTargetIds is null)
            yield break;

        foreach (var targetId in AdditionalTargetIds)
            yield return targetId;
    }

    /// <summary>Remplace les cibles : la première devient la cible principale.</summary>
    public void SetTargetIds(IReadOnlyList<Guid> targetIds)
    {
        if (targetIds.Count == 0)
            throw new ArgumentException("Un lien doit avoir au moins une cible.", nameof(targetIds));

        TargetId = targetIds[0];
        AdditionalTargetIds = targetIds.Count > 1 ? targetIds.Skip(1).ToList() : null;
    }

    /// <summary>Efface tous les points de contrôle de spline et de Manhattan.</summary>
    public void ClearRouteOffsets()
    {
        ClearSplineOffsets();
        ManhattanPointOffsetX = null;
        ManhattanPointOffsetY = null;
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

    /// <summary>Copie du lien, liste des cibles comprise.</summary>
    public DiagramEdge Clone()
    {
        var clone = (DiagramEdge)MemberwiseClone();
        clone.AdditionalTargetIds = AdditionalTargetIds?.ToList();
        return clone;
    }
}
