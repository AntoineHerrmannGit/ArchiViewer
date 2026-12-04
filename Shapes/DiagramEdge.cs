using System.Text.Json.Serialization;
using ArchiViewer.Colors;
using ArchiViewer.Fillings;
using ArchiViewer.Shapes;

namespace Models.Shapes;

public sealed class DiagramEdge
{
    public const double MaximumLabelAlongOffset = 48;
    public const double MaximumLabelPerpendicularOffset = 24;

    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SourceId { get; set; }
    public Guid TargetId { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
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

    [JsonIgnore]
    public bool HasMultipleTargets => AdditionalTargetIds is { Count: > 0 };

    public IEnumerable<Guid> GetTargetIds()
    {
        yield return TargetId;
        if (AdditionalTargetIds is null)
            yield break;

        foreach (var targetId in AdditionalTargetIds)
            yield return targetId;
    }
}
