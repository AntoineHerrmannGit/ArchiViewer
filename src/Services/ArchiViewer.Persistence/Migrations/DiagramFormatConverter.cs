using System.Text.Json.Nodes;

namespace ArchiViewer.Persistence.Migrations;

/// <summary>Applique les conversions enregistrées, dans leur ordre d’enregistrement.</summary>
public sealed class DiagramFormatConverter(IEnumerable<IDiagramFormatMigration> migrations) : IDiagramFormatConverter
{
    private readonly IReadOnlyList<IDiagramFormatMigration> _migrations = migrations.ToArray();

    public string Convert(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (JsonNode.Parse(json) is not JsonObject root)
            return json;

        var changed = false;
        foreach (var migration in _migrations)
            changed |= migration.Apply(root);

        return changed ? root.ToJsonString() : json;
    }
}
