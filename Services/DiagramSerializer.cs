using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using ArchiViewer.Colors;
using Models.Shapes;

namespace Models;

public static class DiagramSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serialize(DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        Validate(document);
        return JsonSerializer.Serialize(document, Options);
    }

    public static DiagramDocument Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var normalizedJson = NormalizeLegacyTransparentFilling(json);
        var document = JsonSerializer.Deserialize<DiagramDocument>(normalizedJson, Options);
        if (document is null)
        {
            throw new InvalidDataException("Le fichier ne contient pas un diagramme ArchiViewer valide ou utilise une version non prise en charge.");
        }

        Validate(document);
        return document;
    }

    private static string NormalizeLegacyTransparentFilling(string json)
    {
        var root = JsonNode.Parse(json);
        if (root is not JsonObject rootObject ||
            FindPropertyName(rootObject, "Nodes") is not { } nodesProperty ||
            rootObject[nodesProperty] is not JsonArray nodes)
        {
            return json;
        }

        var changed = false;
        foreach (var node in nodes.OfType<JsonObject>())
        {
            if (FindPropertyName(node, "Filling") is not { } fillingProperty)
                continue;

            var fillingValue = node[fillingProperty];
            var isLegacyTransparent = fillingValue is JsonValue value &&
                ((value.TryGetValue<string>(out var style) &&
                  string.Equals(style, "Transparent", StringComparison.OrdinalIgnoreCase)) ||
                 (value.TryGetValue<int>(out var numericStyle) && numericStyle == 0));
            if (!isLegacyTransparent)
                continue;

            node[fillingProperty] = "Solid";
            var fillColorProperty = FindPropertyName(node, "FillColor");
            if (fillColorProperty is null)
            {
                node["FillColor"] = "Transparent";
            }
            else if (node[fillColorProperty] is { } fillColorValue &&
                     IsDefinedColorValue(fillColorValue))
            {
                node[fillColorProperty] = "Transparent";
            }
            changed = true;
        }

        return changed ? root.ToJsonString() : json;
    }

    private static bool IsDefinedColorValue(JsonNode? value)
    {
        if (value is not JsonValue jsonValue)
            return false;

        if (jsonValue.TryGetValue<string>(out var colorName))
            return Enum.TryParse<ColorEnum>(colorName, ignoreCase: true, out var color) &&
                   Enum.IsDefined(color);

        return jsonValue.TryGetValue<int>(out var numericColor) &&
               Enum.IsDefined(typeof(ColorEnum), numericColor);
    }

    private static string? FindPropertyName(JsonObject jsonObject, string propertyName)
    {
        foreach (var property in jsonObject)
        {
            if (string.Equals(property.Key, propertyName, StringComparison.OrdinalIgnoreCase))
                return property.Key;
        }

        return null;
    }

    private static void Validate(DiagramDocument document)
    {
        if (document.Version != 1 || string.IsNullOrWhiteSpace(document.Title) ||
            document.Nodes is null || document.Edges is null)
        {
            throw new InvalidDataException("Le fichier ne contient pas un diagramme ArchiViewer valide ou utilise une version non prise en charge.");
        }

        var nodeIds = new HashSet<Guid>();
        foreach (var node in document.Nodes)
        {
            if (node is null || node.Id == Guid.Empty || !nodeIds.Add(node.Id) ||
                node.Title is null ||
                !Enum.IsDefined(node.Shape) || !Enum.IsDefined(node.FillColor) ||
                node.TextColor is { } textColor &&
                    (!Enum.IsDefined(textColor) || textColor == ColorEnum.Transparent) ||
                !Enum.IsDefined(node.BorderColor) || !Enum.IsDefined(node.BorderStyle) ||
                !Enum.IsDefined(node.Filling) ||
                !double.IsFinite(node.X) || !double.IsFinite(node.Y) ||
                !double.IsFinite(node.Width) || !double.IsFinite(node.Height) ||
                node.X < 0 || node.Y < 0 || node.Width <= 0 || node.Height <= 0 ||
                node.LayerOrder < 0 || node.LayerOrder > int.MaxValue / 2 ||
                node.BorderThickness < 1)
            {
                throw new InvalidDataException("Le diagramme contient une forme invalide.");
            }
        }

        if (document.Nodes
            .Where(node => node.GroupId is not null)
            .GroupBy(node => node.GroupId)
            .Any(group => group.Key == Guid.Empty || group.Count() < 2))
        {
            throw new InvalidDataException("Le diagramme contient un groupe invalide.");
        }

        var edgeIds = new HashSet<Guid>();
        foreach (var edge in document.Edges)
        {
            var targetIds = edge?.GetTargetIds().ToArray() ?? [];
            if (edge is null || edge.Id == Guid.Empty || !edgeIds.Add(edge.Id) ||
                !nodeIds.Contains(edge.SourceId) || targetIds.Length == 0 ||
                targetIds.Any(targetId => !nodeIds.Contains(targetId)) ||
                targetIds.Distinct().Count() != targetIds.Length ||
                targetIds.Length > 1 && targetIds.Contains(edge.SourceId) ||
                !Enum.IsDefined(edge.Direction) || !Enum.IsDefined(edge.Routing) ||
                !Enum.IsDefined(edge.StrokeColor) || !Enum.IsDefined(edge.StrokeStyle) ||
                edge.LayerOrder < 0 || edge.LayerOrder > int.MaxValue / 2 ||
                edge.Control1OffsetX is { } control1X && !double.IsFinite(control1X) ||
                edge.Control1OffsetY is { } control1Y && !double.IsFinite(control1Y) ||
                edge.Control2OffsetX is { } control2X && !double.IsFinite(control2X) ||
                edge.ManhattanPointOffsetX is { } manhattanX && !double.IsFinite(manhattanX) ||
                edge.ManhattanPointOffsetY is { } manhattanY && !double.IsFinite(manhattanY) ||
                edge.Control2OffsetY is { } control2Y && !double.IsFinite(control2Y) ||
                edge.SplinePointOffsetX is { } splineX && !double.IsFinite(splineX) ||
                edge.SplinePointOffsetY is { } splineY && !double.IsFinite(splineY) ||
                !double.IsFinite(edge.LabelOffsetAlong) ||
                Math.Abs(edge.LabelOffsetAlong) > DiagramEdge.MaximumLabelAlongOffset ||
                !double.IsFinite(edge.LabelOffsetPerpendicular) ||
                Math.Abs(edge.LabelOffsetPerpendicular) > DiagramEdge.MaximumLabelPerpendicularOffset ||
                edge.Control1OffsetX.HasValue != edge.Control1OffsetY.HasValue ||
                edge.Control2OffsetX.HasValue != edge.Control2OffsetY.HasValue ||
                edge.SplinePointOffsetX.HasValue != edge.SplinePointOffsetY.HasValue ||
                edge.ManhattanBendCount is not (1 or 2) ||
                edge.ManhattanPointOffsetX.HasValue != edge.ManhattanPointOffsetY.HasValue)
            {
                throw new InvalidDataException("Le diagramme contient un lien invalide.");
            }
        }
    }
}
