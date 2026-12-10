using ArchiViewer.Domain.Styling;
using ArchiViewer.ShapeLibrary.Icons;

namespace ArchiViewer.ShapeLibrary.Libraries;

/// <summary>Bibliothèque « Infrastructure » : calcul, données, échanges et réseau.</summary>
public sealed class InfrastructureLibrary : IShapeLibrary
{
    public string Id => "infrastructure";

    public string Name => "Infrastructure";

    public int Order => 0;

    public IReadOnlyList<ShapeTemplate> Templates { get; } =
    [
        new("infrastructure.serveur", "Serveur", ShapeIcons.Server, ColorEnum.Blue100, ColorEnum.Blue500, "machine hôte vm"),
        new("infrastructure.base-de-donnees", "Base de données", ShapeIcons.Database, ColorEnum.Teal100, ColorEnum.Teal500, "bdd sql table"),
        new("infrastructure.cache", "Cache", ShapeIcons.Cache, ColorEnum.Amber100, ColorEnum.Amber500, "mémoire rapide"),
        new("infrastructure.stockage", "Stockage", ShapeIcons.Storage, ColorEnum.Teal100, ColorEnum.Teal500, "disque fichiers objets"),
        new("infrastructure.file-de-messages", "File de messages", ShapeIcons.MessageQueue, ColorEnum.Lavender100, ColorEnum.Lavender500, "queue message asynchrone"),
        new("infrastructure.bus-evenements", "Bus d’événements", ShapeIcons.EventBus, ColorEnum.Lavender100, ColorEnum.Lavender500, "événement publication abonnement"),
        new("infrastructure.passerelle-api", "Passerelle API", ShapeIcons.ApiGateway, ColorEnum.Indigo100, ColorEnum.Indigo500, "gateway api entrée"),
        new("infrastructure.repartiteur-de-charge", "Répartiteur de charge", ShapeIcons.LoadBalancer, ColorEnum.Indigo100, ColorEnum.Indigo500, "load balancer réseau"),
        new("infrastructure.conteneur", "Conteneur", ShapeIcons.Container, ColorEnum.Blue100, ColorEnum.Blue500, "docker pod image"),
        new("infrastructure.fonction", "Fonction", ShapeIcons.Function, ColorEnum.Orange100, ColorEnum.Orange500, "serverless lambda"),
        new("infrastructure.nuage", "Nuage", ShapeIcons.Cloud, ColorEnum.Cyan100, ColorEnum.Cyan500, "cloud hébergement"),
        new("infrastructure.cdn", "CDN", ShapeIcons.Globe, ColorEnum.Cyan100, ColorEnum.Cyan500, "diffusion contenu internet web")
    ];
}
