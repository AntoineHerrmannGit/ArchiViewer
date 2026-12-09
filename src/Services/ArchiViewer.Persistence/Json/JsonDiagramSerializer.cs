using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Validation;

namespace ArchiViewer.Persistence.Json;

/// <summary>
/// Format JSON ArchiViewer, unique et strict : JSON indenté, propriétés dans l’ordre de déclaration des modèles,
/// énumérations écrites par leur nom. Toutes les propriétés modifiables sont écrites, et toutes sont exigées à la
/// lecture ; une propriété inconnue, une énumération donnée par un nombre ou une casse différente font refuser le
/// fichier. Les propriétés calculées ne sont pas écrites.
/// </summary>
public sealed class JsonDiagramSerializer(IDiagramValidator validator) : IDiagramSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { ApplyDiagramContract } }
    };

    public string Serialize(DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        validator.Validate(document);
        return JsonSerializer.Serialize(document, Options);
    }

    public DiagramDocument Deserialize(string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        DiagramDocument? document;
        try
        {
            document = JsonSerializer.Deserialize<DiagramDocument>(content, Options);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Le fichier n’est pas un diagramme ArchiViewer valide : {exception.Message}", exception);
        }

        if (document is null)
            throw new InvalidDataException(DiagramValidator.InvalidDocumentMessage);

        validator.Validate(document);
        return document;
    }

    private static void ApplyDiagramContract(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Kind != JsonTypeInfoKind.Object ||
            typeInfo.Type.Namespace?.StartsWith("ArchiViewer.Domain", StringComparison.Ordinal) != true)
            return;

        for (var index = typeInfo.Properties.Count - 1; index >= 0; index--)
        {
            var property = typeInfo.Properties[index];
            if (property.Set is null)
                typeInfo.Properties.RemoveAt(index); // Propriété calculée : jamais écrite.
            else
                property.IsRequired = true;
        }
    }
}
