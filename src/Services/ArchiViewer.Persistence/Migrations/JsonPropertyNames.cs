using System.Text.Json.Nodes;

namespace ArchiViewer.Persistence.Migrations;

/// <summary>Recherche de propriétés JSON sans tenir compte de la casse.</summary>
public static class JsonPropertyNames
{
    /// <summary>Nom réel de la propriété, ou null si elle est absente.</summary>
    public static string? Find(JsonObject jsonObject, string propertyName)
    {
        foreach (var property in jsonObject)
        {
            if (string.Equals(property.Key, propertyName, StringComparison.OrdinalIgnoreCase))
                return property.Key;
        }

        return null;
    }
}
