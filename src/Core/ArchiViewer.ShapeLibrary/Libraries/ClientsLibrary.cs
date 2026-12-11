using ArchiViewer.Domain.Styling;
using ArchiViewer.ShapeLibrary.Icons;

namespace ArchiViewer.ShapeLibrary.Libraries;

/// <summary>Bibliothèque « Clients » : personnes et appareils.</summary>
public sealed class ClientsLibrary : IShapeLibrary
{
    public string Id => "clients";

    public string Name => "Clients";

    public int Order => 1;

    public IReadOnlyList<ShapeTemplate> Templates { get; } =
    [
        new("clients.utilisateur", "Utilisateur", ShapeIcons.User, ColorEnum.Sage400, "personne acteur"),
        new("clients.equipe", "Équipe", ShapeIcons.Team, ColorEnum.Sage400, "groupe personnes"),
        new("clients.navigateur", "Navigateur", ShapeIcons.Browser, ColorEnum.Graphite400, "web site page"),
        new("clients.mobile", "Mobile", ShapeIcons.Mobile, ColorEnum.Graphite400, "téléphone application"),
        new("clients.poste-de-travail", "Poste de travail", ShapeIcons.Workstation, ColorEnum.Graphite400, "ordinateur bureau pc")
    ];
}
