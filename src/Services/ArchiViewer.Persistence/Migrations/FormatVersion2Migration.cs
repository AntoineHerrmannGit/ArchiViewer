using System.Text.Json.Nodes;

namespace ArchiViewer.Persistence.Migrations;

/// <summary>
/// Version 1 → 2. La version 2 ajoute la forme « Note » (titre et zone de texte) : un fichier de version 1 n’en
/// contient pas, et les nouvelles propriétés prennent leur valeur par défaut. Seul le numéro de version change.
/// Un fichier de version plus récente que celle de l’application n’est pas touché : la validation le refuse.
/// </summary>
public sealed class FormatVersion2Migration : IDiagramFormatMigration
{
    public bool Apply(JsonObject root)
    {
        if (JsonPropertyNames.Find(root, "Version") is not { } versionProperty ||
            root[versionProperty] is not JsonValue value ||
            !value.TryGetValue<int>(out var version) ||
            version != 1)
        {
            return false;
        }

        root[versionProperty] = 2;
        return true;
    }
}
