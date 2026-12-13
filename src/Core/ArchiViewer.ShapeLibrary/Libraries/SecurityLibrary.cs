using ArchiViewer.Domain.Styling;
using ArchiViewer.ShapeLibrary.Icons;

namespace ArchiViewer.ShapeLibrary.Libraries;

/// <summary>Bibliothèque « Sécurité et suivi ».</summary>
public sealed class SecurityLibrary : IShapeLibrary
{
    public string Id => "securite";

    public string Name => "Sécurité et suivi";

    public int Order => 3;

    public IReadOnlyList<ShapeTemplate> Templates { get; } =
    [
        new IconTemplate("securite.authentification", "Authentification", ShapeIcons.Lock, ColorEnum.Rose400, "cadenas identité connexion"),
        new IconTemplate("securite.secrets", "Secrets", ShapeIcons.Key, ColorEnum.Rose400, "clé coffre chiffrement"),
        new IconTemplate("securite.journal", "Journal", ShapeIcons.Log, ColorEnum.Terracotta400, "logs traces audit"),
        new IconTemplate("securite.supervision", "Supervision", ShapeIcons.Monitoring, ColorEnum.Terracotta400, "surveillance métriques alertes monitoring")
    ];
}
