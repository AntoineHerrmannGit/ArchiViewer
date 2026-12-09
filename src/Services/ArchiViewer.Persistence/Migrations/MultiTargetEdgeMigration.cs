using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace ArchiViewer.Persistence.Migrations;

/// <summary>
/// Les liens multi-cibles (une source, un tronc, une branche par cible) ont été retirés : ils ne respectaient pas
/// les règles de l’optimiseur. Un ancien lien multi-cibles devient un lien simple par cible, placé juste après lui,
/// avec le même style et le même libellé. Les réglages manuels du tracé et la position du libellé, qui décrivaient
/// le tronc, sont réinitialisés. L’identifiant des nouveaux liens est déduit de l’ancien lien et de la cible :
/// rouvrir le même fichier donne les mêmes identifiants.
/// </summary>
public sealed class MultiTargetEdgeMigration : IDiagramFormatMigration
{
    private const string AdditionalTargetIds = "AdditionalTargetIds";

    private static readonly string[] RouteProperties =
    [
        "Control1OffsetX", "Control1OffsetY", "Control2OffsetX", "Control2OffsetY",
        "SplinePointOffsetX", "SplinePointOffsetY", "ManhattanPointOffsetX", "ManhattanPointOffsetY"
    ];

    public bool Apply(JsonObject root)
    {
        if (JsonPropertyNames.Find(root, "Edges") is not { } edgesProperty || root[edgesProperty] is not JsonArray edges)
            return false;

        var changed = false;
        for (var index = 0; index < edges.Count; index++)
        {
            if (edges[index] is not JsonObject edge || JsonPropertyNames.Find(edge, AdditionalTargetIds) is not { } property)
                continue;

            var additional = edge[property] as JsonArray;
            edge.Remove(property);
            changed = true;
            if (additional is null || additional.Count == 0)
                continue;

            var source = ReadString(edge, "SourceId");
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (ReadString(edge, "TargetId") is { } mainTarget)
                seen.Add(mainTarget);
            if (source is not null)
                seen.Add(source);

            ResetRoute(edge);
            var edgeId = ReadString(edge, "Id") ?? string.Empty;
            var insertAt = index + 1;
            foreach (var target in additional.Select(value => value?.GetValue<string>()).OfType<string>())
            {
                if (!seen.Add(target))
                    continue;

                var copy = (JsonObject)edge.DeepClone();
                SetString(copy, "Id", DeriveId(edgeId, target).ToString());
                SetString(copy, "TargetId", target);
                edges.Insert(insertAt++, copy);
            }
            index = insertAt - 1;
        }
        return changed;
    }

    private static void ResetRoute(JsonObject edge)
    {
        foreach (var name in RouteProperties)
        {
            if (JsonPropertyNames.Find(edge, name) is { } property)
                edge[property] = null;
        }
        foreach (var name in new[] { "LabelOffsetAlong", "LabelOffsetPerpendicular" })
        {
            if (JsonPropertyNames.Find(edge, name) is { } property)
                edge[property] = 0;
        }
    }

    private static string? ReadString(JsonObject jsonObject, string name) =>
        JsonPropertyNames.Find(jsonObject, name) is { } property && jsonObject[property] is JsonValue value &&
        value.TryGetValue<string>(out var text) ? text : null;

    private static void SetString(JsonObject jsonObject, string name, string value) =>
        jsonObject[JsonPropertyNames.Find(jsonObject, name) ?? name] = value;

    /// <summary>Identifiant stable : empreinte de l’ancien lien et de la cible.</summary>
    private static Guid DeriveId(string edgeId, string target) =>
        new(MD5.HashData(Encoding.UTF8.GetBytes($"{edgeId}→{target}")));
}
