using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArchiViewer.Settings;

/// <summary>Lit et écrit la position des onglets sous la forme exacte « Top », « Left » ou « Right ».</summary>
public sealed class DocumentTabPlacementJsonConverter : JsonConverter<DocumentTabPlacement>
{
    public override DocumentTabPlacement Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String && reader.GetString() is { } value &&
        Enum.GetNames<DocumentTabPlacement>().Contains(value, StringComparer.Ordinal)
            ? Enum.Parse<DocumentTabPlacement>(value)
            : throw new JsonException("La position des onglets doit valoir « Top », « Left » ou « Right ».");

    public override void Write(Utf8JsonWriter writer, DocumentTabPlacement value, JsonSerializerOptions options)
    {
        if (!Enum.IsDefined(value))
            throw new JsonException($"Position des onglets inconnue : {value}.");
        writer.WriteStringValue(value.ToString());
    }
}
