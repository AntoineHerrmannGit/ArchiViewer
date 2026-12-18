namespace ArchiViewer.Layout;

/// <summary>Bilan d’une mise en page.</summary>
/// <param name="IsImproved">Faux si aucune disposition meilleure n’a été trouvée (le résultat ne déplace alors rien).</param>
/// <param name="CrossingsBefore">Croisements de liens avant.</param>
/// <param name="CrossingsAfter">Croisements de liens après.</param>
/// <param name="OverlapsAfter">Paires de formes qui se chevauchent encore.</param>
/// <param name="EdgesThroughShapesAfter">Liens qui passent encore sous une forme (paires lien-forme).</param>
/// <param name="OverlapsBefore">Paires de formes qui se chevauchaient avant (0 si le moteur ne le mesure pas).</param>
/// <param name="EdgesThroughShapesBefore">Liens qui passaient sous une forme avant (0 si le moteur ne le mesure pas).</param>
/// <param name="EdgesNearShapesBefore">Liens qui frôlaient une forme avant, sans passer dessous (paires lien-forme ; 0 si le
/// moteur ne le mesure pas).</param>
/// <param name="EdgesNearShapesAfter">Liens qui frôlent encore une forme (paires lien-forme).</param>
/// <param name="SuperposedBefore">Paires de liens superposés avant (0 si le moteur ne le mesure pas).</param>
/// <param name="SuperposedAfter">Paires de liens encore superposés.</param>
public sealed record LayoutReport(
    bool IsImproved,
    int CrossingsBefore,
    int CrossingsAfter,
    int OverlapsAfter,
    int EdgesThroughShapesAfter,
    int OverlapsBefore = 0,
    int EdgesThroughShapesBefore = 0,
    int EdgesNearShapesBefore = 0,
    int EdgesNearShapesAfter = 0,
    int SuperposedBefore = 0,
    int SuperposedAfter = 0);
