using ArchiViewer.Layout.Layered.Evaluation;
using ArchiViewer.Layout.Layered.Model;
using ArchiViewer.Layout.Layered.Placement;

namespace ArchiViewer.Layout.Layered.Routing;

/// <summary>
/// Dénouage des points d’attache : deux liens qui partent du bas d’une même forme (ou arrivent en haut) peuvent se
/// croiser alors qu’en échangeant leurs points d’attache ils seraient côte à côte. Sur chaque bord, on essaie
/// d’échanger deux points d’attache (toutes les paires jusqu’à <see cref="MaximumPaired"/> liens, les voisins
/// au-delà), et l’échange qui donne le meilleur tracé exact est gardé s’il est meilleur que l’actuel.
/// <para>
/// Seul le morceau qui porte le décalage du lien peut changer de point d’attache. Un morceau qui descend dans une
/// colonne à l’aplomb de sa forme (rattachée à elle par <see cref="ColumnPlacement"/>) garde le sien : la colonne
/// quitterait l’aplomb, ou le lien aurait deux décalages. Les points d’attache restent les mêmes sur chaque bord ;
/// seuls les liens qui les occupent changent.
/// </para>
/// </summary>
internal static class PortUntangling
{
    /// <summary>Liens d’un bord au-delà desquels seuls les voisins sont échangés.</summary>
    public const int MaximumPaired = 6;

    /// <summary>Tours au plus sur l’ensemble des bords : un échange peut en permettre un autre.</summary>
    private const int Passes = 3;

    /// <param name="graph">Graphe en étages.</param>
    /// <param name="placement">Placement de départ (il n’est pas modifié).</param>
    /// <param name="initial">Qualité du tracé de départ.</param>
    /// <param name="measure">Qualité exacte du tracé obtenu avec un placement.</param>
    /// <param name="isBetter">Vrai si la première qualité est meilleure que la seconde.</param>
    public static (LayerPlacement Placement, QualityMeasure Quality) Apply(
        LayeredGraph graph, LayerPlacement placement, QualityMeasure initial,
        Func<LayerPlacement, QualityMeasure> measure, Func<QualityMeasure, QualityMeasure, bool> isBetter)
    {
        var (current, quality) = (placement, initial);
        for (var pass = 0; pass < Passes; pass++)
        {
            var improved = false;
            for (var vertex = 0; vertex < graph.Vertices.Count; vertex++)
            {
                if (graph.Vertices[vertex].IsDummy)
                    continue;
                foreach (var bottom in new[] { true, false })
                {
                    var segments = Swappable(graph, current, vertex, bottom);
                    (LayerPlacement Placement, QualityMeasure Quality)? best = null;
                    foreach (var (first, second) in Pairs(segments))
                    {
                        var trial = Swap(current, first, second, bottom);
                        var trialQuality = measure(trial);
                        if (isBetter(trialQuality, best?.Quality ?? quality))
                            best = (trial, trialQuality);
                    }
                    if (best is { } kept)
                    {
                        (current, quality) = kept;
                        improved = true;
                    }
                }
            }
            if (!improved)
                break;
        }
        return (current, quality);
    }

    /// <summary>Morceaux d’un bord dont le point d’attache peut changer, de gauche à droite.</summary>
    private static List<int> Swappable(LayeredGraph graph, LayerPlacement placement, int vertex, bool bottom)
    {
        var segments = bottom ? graph.Down[vertex] : graph.Up[vertex];
        return segments
            .Where(segment =>
            {
                var other = bottom ? graph.Segments[segment].Lower : graph.Segments[segment].Upper;
                var port = bottom ? placement.BottomPorts[segment] : placement.TopPorts[segment];
                return !(graph.Vertices[other].IsDummy && Math.Abs(placement.Centers[other] - port) < 0.5);
            })
            .OrderBy(segment => bottom ? placement.BottomPorts[segment] : placement.TopPorts[segment])
            .ToList();
    }

    private static IEnumerable<(int First, int Second)> Pairs(List<int> segments)
    {
        for (var first = 0; first < segments.Count; first++)
        {
            for (var second = first + 1; second < segments.Count; second++)
            {
                if (segments.Count <= MaximumPaired || second == first + 1)
                    yield return (segments[first], segments[second]);
            }
        }
    }

    private static LayerPlacement Swap(LayerPlacement placement, int first, int second, bool bottom)
    {
        var ports = (double[])(bottom ? placement.BottomPorts : placement.TopPorts).Clone();
        (ports[first], ports[second]) = (ports[second], ports[first]);
        return bottom ? placement with { BottomPorts = ports } : placement with { TopPorts = ports };
    }
}
