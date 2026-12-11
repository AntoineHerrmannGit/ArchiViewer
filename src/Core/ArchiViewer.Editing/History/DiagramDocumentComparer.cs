using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Editing.History;

/// <summary>Égalité structurelle de deux documents (toutes les propriétés, dans l’ordre).</summary>
public static class DiagramDocumentComparer
{
    public static bool AreEqual(DiagramDocument first, DiagramDocument second)
    {
        if (ReferenceEquals(first, second))
            return true;

        return first.Title == second.Title && first.Kind == second.Kind &&
               first.Nodes.Count == second.Nodes.Count &&
               first.Edges.Count == second.Edges.Count &&
               first.Nodes.Zip(second.Nodes).All(pair => AreEqual(pair.First, pair.Second)) &&
               first.Edges.Zip(second.Edges).All(pair => AreEqual(pair.First, pair.Second));
    }

    private static bool AreEqual(DiagramNode first, DiagramNode second) =>
        first.Id == second.Id && first.Title == second.Title && first.Body == second.Body && first.Shape == second.Shape &&
        first.ShowBodySeparator == second.ShowBodySeparator &&
        first.X.Equals(second.X) && first.Y.Equals(second.Y) &&
        first.Width.Equals(second.Width) && first.Height.Equals(second.Height) &&
        first.TextAlignment == second.TextAlignment && first.FillColor == second.FillColor &&
        first.TextColor == second.TextColor && first.BorderColor == second.BorderColor &&
        first.BorderStyle == second.BorderStyle && first.BorderThickness == second.BorderThickness &&
        first.Filling == second.Filling && first.LayerOrder == second.LayerOrder &&
        first.GroupId == second.GroupId && first.Icon == second.Icon &&
        (ReferenceEquals(first.ImageData, second.ImageData) ||
         first.ImageData is not null && second.ImageData is not null && first.ImageData.AsSpan().SequenceEqual(second.ImageData));

    private static bool AreEqual(DiagramEdge first, DiagramEdge second) =>
        first.Id == second.Id && first.SourceId == second.SourceId &&
        first.TargetId == second.TargetId &&
        first.Label == second.Label &&
        first.LabelOffsetAlong.Equals(second.LabelOffsetAlong) &&
        first.LabelOffsetPerpendicular.Equals(second.LabelOffsetPerpendicular) &&
        first.Direction == second.Direction && first.Routing == second.Routing &&
        first.StrokeColor == second.StrokeColor && first.StrokeStyle == second.StrokeStyle &&
        first.LayerOrder == second.LayerOrder &&
        first.Control1OffsetX == second.Control1OffsetX && first.Control1OffsetY == second.Control1OffsetY &&
        first.Control2OffsetX == second.Control2OffsetX && first.Control2OffsetY == second.Control2OffsetY &&
        first.SplinePointOffsetX == second.SplinePointOffsetX && first.SplinePointOffsetY == second.SplinePointOffsetY &&
        first.ManhattanBendCount == second.ManhattanBendCount &&
        first.ManhattanPointOffsetX == second.ManhattanPointOffsetX &&
        first.ManhattanPointOffsetY == second.ManhattanPointOffsetY &&
        first.Waypoints.SequenceEqual(second.Waypoints);
}
