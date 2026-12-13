using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Layered.Evaluation;

namespace ArchiViewer.Layout.Layered.Routing;

/// <summary>
/// Choix, lien par lien, entre le tracé de l’arbre (points de passage dans les canaux entre étages) et le tracé
/// Manhattan automatique du dessin (chemin choisi parmi I, Z, L, U, détours). Les formes ne bougent pas ; chaque lien,
/// dans l’ordre du document, essaie le tracé automatique, gardé s’il n’augmente pas le coût du diagramme : ni
/// recouvrement ni lien sous une forme de plus, puis pas de croisement de plus. Sinon le lien garde le tracé de l’arbre.
/// Un tracé vide signifie « Manhattan automatique ».
/// </summary>
internal static class AutomaticRouteChoice
{
    /// <param name="routes">Tracés de l’arbre, par lien.</param>
    /// <param name="initial">Qualité avec ces tracés.</param>
    /// <param name="measure">Qualité exacte du diagramme avec d’autres tracés.</param>
    /// <returns>Les tracés retenus (vides pour les liens passés en automatique) et leur qualité.</returns>
    public static (IReadOnlyDictionary<Guid, IReadOnlyList<Point2D>> Routes, QualityMeasure Quality) Apply(
        IReadOnlyList<Guid> edgeIds, IReadOnlyDictionary<Guid, IReadOnlyList<Point2D>> routes, QualityMeasure initial,
        Func<IReadOnlyDictionary<Guid, IReadOnlyList<Point2D>>, QualityMeasure> measure)
    {
        var current = routes.ToDictionary(pair => pair.Key, pair => pair.Value);
        var quality = initial;
        foreach (var edgeId in edgeIds)
        {
            if (!current.TryGetValue(edgeId, out var route) || route.Count == 0)
                continue;

            current[edgeId] = [];
            var trial = measure(current);
            if (Cost(trial).CompareTo(Cost(quality)) <= 0)
                quality = trial;
            else
                current[edgeId] = route;
        }
        return (current, quality);
    }

    private static (int Faults, int Crossings) Cost(QualityMeasure quality) =>
        (quality.Overlaps + quality.EdgesThroughShapes, quality.Crossings);
}
