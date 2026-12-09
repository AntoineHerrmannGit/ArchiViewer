using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArchiViewer.Settings;

/// <summary>Lit et écrit le thème sous la forme exacte « Light » ou « Dark » (sensible à la casse, sans nombre).</summary>
public sealed class AppThemeJsonConverter : JsonConverter<AppTheme>
{
    public override AppTheme Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String && reader.GetString() is { } value &&
        Enum.GetNames<AppTheme>().Contains(value, StringComparer.Ordinal)
            ? Enum.Parse<AppTheme>(value)
            : throw new JsonException("Le thème doit valoir « Light » ou « Dark ».");

    public override void Write(Utf8JsonWriter writer, AppTheme value, JsonSerializerOptions options)
    {
        if (!Enum.IsDefined(value))
            throw new JsonException($"Thème inconnu : {value}.");
        writer.WriteStringValue(value.ToString());
    }
}
