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
        new("securite.authentification", "Authentification", ShapeIcons.Lock, ColorEnum.Rose400, "cadenas identité connexion"),
        new("securite.secrets", "Secrets", ShapeIcons.Key, ColorEnum.Rose400, "clé coffre chiffrement"),
        new("securite.journal", "Journal", ShapeIcons.Log, ColorEnum.Terracotta400, "logs traces audit"),
        new("securite.supervision", "Supervision", ShapeIcons.Monitoring, ColorEnum.Terracotta400, "surveillance métriques alertes monitoring")
    ];
}
