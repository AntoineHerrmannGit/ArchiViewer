using System.Text.Json.Nodes;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Persistence.Migrations;

/// <summary>
/// Ancien remplissage « Transparent » (ou 0) : devient un remplissage « Solid »
/// avec une couleur de remplissage transparente.
/// </summary>
public sealed class TransparentFillingMigration : IDiagramFormatMigration
{
    public bool Apply(JsonObject root)
    {
        if (JsonPropertyNames.Find(root, "Nodes") is not { } nodesProperty || root[nodesProperty] is not JsonArray nodes)
            return false;

        var changed = false;
        foreach (var node in nodes.OfType<JsonObject>())
        {
            if (JsonPropertyNames.Find(node, "Filling") is not { } fillingProperty || !IsLegacyTransparent(node[fillingProperty]))
                continue;

            node[fillingProperty] = nameof(FillingStyle.Solid);
            var fillColorProperty = JsonPropertyNames.Find(node, "FillColor");
            if (fillColorProperty is null)
                node["FillColor"] = nameof(ColorEnum.Transparent);
            else if (node[fillColorProperty] is { } fillColorValue && IsDefinedColorValue(fillColorValue))
                node[fillColorProperty] = nameof(ColorEnum.Transparent);
            changed = true;
        }

        return changed;
    }

    private static bool IsLegacyTransparent(JsonNode? value) =>
        value is JsonValue jsonValue &&
        ((jsonValue.TryGetValue<string>(out var style) &&
          string.Equals(style, "Transparent", StringComparison.OrdinalIgnoreCase)) ||
         (jsonValue.TryGetValue<int>(out var numericStyle) && numericStyle == 0));

    private static bool IsDefinedColorValue(JsonNode value)
    {
        if (value is not JsonValue jsonValue)
            return false;

        if (jsonValue.TryGetValue<string>(out var colorName))
            return Enum.TryParse<ColorEnum>(colorName, ignoreCase: true, out var color) && Enum.IsDefined(color);

        return jsonValue.TryGetValue<int>(out var numericColor) && Enum.IsDefined(typeof(ColorEnum), numericColor);
    }
}
