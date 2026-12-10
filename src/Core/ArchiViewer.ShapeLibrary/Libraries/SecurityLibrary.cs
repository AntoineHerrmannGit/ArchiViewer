using ArchiViewer.Domain.Styling;
using ArchiViewer.ShapeLibrary.Icons;

namespace ArchiViewer.ShapeLibrary.Libraries;

/// <summary>Bibliothèque « Sécurité et suivi ».</summary>
public sealed class SecurityLibrary : IShapeLibrary
{
    public string Id => "securite";

    public string Name => "Sécurité et suivi";

    public int Order => 2;

    public IReadOnlyList<ShapeTemplate> Templates { get; } =
    [
        new("securite.authentification", "Authentification", ShapeIcons.Lock, ColorEnum.Rose100, ColorEnum.Rose500, "cadenas identité connexion"),
        new("securite.secrets", "Secrets", ShapeIcons.Key, ColorEnum.Rose100, ColorEnum.Rose500, "clé coffre chiffrement"),
        new("securite.journal", "Journal", ShapeIcons.Log, ColorEnum.Terracotta100, ColorEnum.Terracotta500, "logs traces audit"),
        new("securite.supervision", "Supervision", ShapeIcons.Monitoring, ColorEnum.Terracotta100, ColorEnum.Terracotta500, "surveillance métriques alertes monitoring")
    ];
}
