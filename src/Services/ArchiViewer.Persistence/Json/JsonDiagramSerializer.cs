using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Migrations;
using ArchiViewer.Persistence.Validation;

namespace ArchiViewer.Persistence.Json;

/// <summary>
/// Format JSON ArchiViewer : JSON indenté, énumérations en texte, propriétés dans l’ordre
/// de déclaration des modèles ; les propriétés calculées ne sont pas écrites. Les propriétés propres aux notes
/// (<see cref="DiagramNode.Body"/>, <see cref="DiagramNode.ShowBodySeparator"/>) ne sont écrites que pour une note
/// (et la zone de texte, aussi quand elle n’est pas vide, pour ne pas la perdre si la forme a changé).
/// </summary>
public sealed class JsonDiagramSerializer(IDiagramValidator validator, IDiagramFormatConverter converter) : IDiagramSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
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
            document = JsonSerializer.Deserialize<DiagramDocument>(converter.Convert(content), Options);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Le fichier n’est pas un JSON valide : {exception.Message}", exception);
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

        // Propriétés calculées (sans accesseur set) : jamais écrites.
        for (var index = typeInfo.Properties.Count - 1; index >= 0; index--)
        {
            if (typeInfo.Properties[index].Set is null)
                typeInfo.Properties.RemoveAt(index);
        }

        if (typeInfo.Type != typeof(DiagramNode))
            return;
        foreach (var property in typeInfo.Properties)
        {
            property.ShouldSerialize = property.Name switch
            {
                nameof(DiagramNode.Body) => (owner, _) => owner is DiagramNode node && (node.IsNote || node.Body.Length > 0),
                nameof(DiagramNode.ShowBodySeparator) => (owner, _) => owner is DiagramNode { IsNote: true },
                _ => property.ShouldSerialize
            };
        }
    }
}
