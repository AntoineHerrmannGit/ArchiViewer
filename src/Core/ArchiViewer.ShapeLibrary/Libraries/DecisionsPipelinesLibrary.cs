using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.ShapeLibrary.Icons;

namespace ArchiViewer.ShapeLibrary.Libraries;

/// <summary>
/// Bibliothèque « Décisions et pipelines » : formes de logigramme préréglées (titre = nom de la tuile), puis icônes
/// des étapes d’un pipeline d’intégration et de livraison.
/// </summary>
public sealed class DecisionsPipelinesLibrary : IShapeLibrary
{
    public string Id => "decisions-et-pipelines";

    public string Name => "Décisions et pipelines";

    public int Order => 5;

    public IReadOnlyList<ShapeTemplate> Templates { get; } =
    [
        new BasicShapeTemplate("pipeline.debut-fin", "Début / Fin", DiagramShapeKind.Ellipse, ShapeIcons.Terminal, ColorEnum.Blue400,
            "début fin départ arrivée terminal start end logigramme"),
        new BasicShapeTemplate("pipeline.etape", "Étape", DiagramShapeKind.Rectangle, ShapeIcons.Rectangle, ColorEnum.Blue400,
            "étape action traitement processus logigramme"),
        new BasicShapeTemplate("pipeline.decision", "Décision", DiagramShapeKind.Diamond, ShapeIcons.Diamond, ColorEnum.Blue400,
            "décision condition choix si branche logigramme"),
        new BasicShapeTemplate("pipeline.entree-sortie", "Entrée / Sortie", DiagramShapeKind.Parallelogram, ShapeIcons.Parallelogram, ColorEnum.Blue400,
            "entrée sortie saisie affichage données logigramme"),
        new BasicShapeTemplate("pipeline.arret", "Arrêt", DiagramShapeKind.Octagon, ShapeIcons.Octagon, ColorEnum.Blue400,
            "arrêt stop interruption fin logigramme"),
        new IconTemplate("pipeline.sous-processus", "Sous-processus", ShapeIcons.SubProcess, ColorEnum.Blue400,
            "sous-processus procédure appel prédéfini"),
        new IconTemplate("pipeline.declencheur", "Déclencheur", ShapeIcons.Trigger, ColorEnum.Lime400,
            "déclencheur trigger démarrage commit push planification"),
        new IconTemplate("pipeline.compilation", "Compilation", ShapeIcons.Build, ColorEnum.Blue400,
            "build compilation construction"),
        new IconTemplate("pipeline.tests", "Tests", ShapeIcons.Tests, ColorEnum.Teal400,
            "tests vérification qualité unitaires"),
        new IconTemplate("pipeline.porte-de-qualite", "Porte de qualité", ShapeIcons.QualityGate, ColorEnum.Amber400,
            "porte qualité seuil gate contrôle"),
        new IconTemplate("pipeline.approbation", "Approbation", ShapeIcons.Approval, ColorEnum.Sage400,
            "approbation validation accord succès"),
        new IconTemplate("pipeline.rejet", "Rejet", ShapeIcons.Rejection, ColorEnum.Red400,
            "rejet refus échec erreur"),
        new IconTemplate("pipeline.artefact", "Artefact", ShapeIcons.Artifact, ColorEnum.Orange400,
            "artefact paquet livrable package version"),
        new IconTemplate("pipeline.deploiement", "Déploiement", ShapeIcons.Deployment, ColorEnum.Indigo400,
            "déploiement livraison mise en production release"),
        new IconTemplate("pipeline.attente", "Attente", ShapeIcons.Wait, ColorEnum.Graphite400,
            "attente délai minuterie pause"),
        new IconTemplate("pipeline.parallele", "Parallèle", ShapeIcons.Parallel, ColorEnum.Purple400,
            "parallèle division fork branches"),
        new IconTemplate("pipeline.fusion", "Fusion", ShapeIcons.Merge, ColorEnum.Purple400,
            "fusion jonction join rassemblement"),
        new IconTemplate("pipeline.boucle", "Boucle", ShapeIcons.Loop, ColorEnum.Cyan400,
            "boucle répétition itération nouvel essai"),
        new IconTemplate("pipeline.notification", "Notification", ShapeIcons.Notification, ColorEnum.Rose400,
            "notification alerte message courriel")
    ];
}
