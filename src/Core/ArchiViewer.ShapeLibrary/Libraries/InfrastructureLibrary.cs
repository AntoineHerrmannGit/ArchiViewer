using ArchiViewer.Domain.Styling;
using ArchiViewer.ShapeLibrary.Icons;

namespace ArchiViewer.ShapeLibrary.Libraries;

/// <summary>Bibliothèque « Infrastructure » : calcul, données, échanges et réseau.</summary>
public sealed class InfrastructureLibrary : IShapeLibrary
{
    public string Id => "infrastructure";

    public string Name => "Infrastructure";

    public int Order => 1;

    public IReadOnlyList<ShapeTemplate> Templates { get; } =
    [
        new IconTemplate("infrastructure.serveur", "Serveur", ShapeIcons.Server, ColorEnum.Blue400, "machine hôte vm"),
        new IconTemplate("infrastructure.base-de-donnees", "Base de données", ShapeIcons.Database, ColorEnum.Teal400, "bdd sql table"),
        new IconTemplate("infrastructure.cache", "Cache", ShapeIcons.Cache, ColorEnum.Amber400, "mémoire rapide"),
        new IconTemplate("infrastructure.stockage", "Stockage", ShapeIcons.Storage, ColorEnum.Teal400, "disque fichiers objets"),
        new IconTemplate("infrastructure.file-de-messages", "File de messages", ShapeIcons.MessageQueue, ColorEnum.Lavender400, "queue message asynchrone"),
        new IconTemplate("infrastructure.bus-evenements", "Bus d’événements", ShapeIcons.EventBus, ColorEnum.Lavender400, "événement publication abonnement"),
        new IconTemplate("infrastructure.passerelle-api", "Passerelle API", ShapeIcons.ApiGateway, ColorEnum.Indigo400, "gateway api entrée"),
        new IconTemplate("infrastructure.repartiteur-de-charge", "Répartiteur de charge", ShapeIcons.LoadBalancer, ColorEnum.Indigo400, "load balancer réseau"),
        new IconTemplate("infrastructure.conteneur", "Conteneur", ShapeIcons.Container, ColorEnum.Blue400, "docker pod image"),
        new IconTemplate("infrastructure.fonction", "Fonction", ShapeIcons.Function, ColorEnum.Orange400, "serverless lambda"),
        new IconTemplate("infrastructure.nuage", "Nuage", ShapeIcons.Cloud, ColorEnum.Cyan400, "cloud hébergement"),
        new IconTemplate("infrastructure.cdn", "CDN", ShapeIcons.Globe, ColorEnum.Cyan400, "diffusion contenu internet web")
    ];
}
