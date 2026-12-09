using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Layered.Model;

namespace ArchiViewer.Layout.Layered.Routing;

/// <summary>
/// Tracé orthogonal des liens. Chaque lien part du bas de son projet et arrive en haut de sa dépendance, par des
/// points d’attache répartis sur le bord et rangés comme les voisins (aucun croisement à l’attache). Entre deux
/// étages, un lien qui se décale emprunte une piste horizontale ; les pistes sont empilées pour qu’aucun lien n’en
/// coupe un autre sans nécessité, et l’espace entre les étages s’agrandit selon leur nombre. Les liens ne passent
/// ainsi jamais sous une forme : ils ne circulent qu’entre les étages ou par les couloirs des points de passage.
/// </summary>
internal sealed class ChannelRouter(LayeredGraph graph, double[] centers, LayeredLayoutOptions options)
{
    private const double Clearance = 1;

    /// <summary>Ordonnée du haut de chaque étage, connue après <see cref="Route"/>.</summary>
    public double[] RankTops { get; private set; } = [];

    /// <summary>Calcule la hauteur des étages et renvoie les points de passage de chaque lien, extrémités exclues.</summary>
    public IReadOnlyDictionary<Guid, IReadOnlyList<Point2D>> Route()
    {
        var (topPorts, bottomPorts) = AssignPorts();
        var segmentTracks = new (double Top, double Bottom, int Track)[graph.Segments.Count];
        var trackCounts = new int[Math.Max(0, graph.Ranks.Count - 1)];

        for (var rank = 0; rank + 1 < graph.Ranks.Count; rank++)
        {
            var channel = graph.Ranks[rank]
                .SelectMany(vertex => graph.Down[vertex])
                .Select(segment => new ChannelSegment(segment, bottomPorts[segment], topPorts[segment]))
                .ToList();
            var tracks = AssignTracks(channel);
            trackCounts[rank] = tracks.Count == 0 ? 0 : tracks.Values.Max() + 1;
            foreach (var segment in channel)
                segmentTracks[segment.Segment] = (segment.Top, segment.Bottom, tracks.GetValueOrDefault(segment.Segment, -1));
        }

        // Étages de haut en bas : la hauteur de la plus haute forme, puis l’espace des pistes.
        RankTops = new double[graph.Ranks.Count];
        var gapTops = new double[trackCounts.Length];
        var gapHeights = new double[trackCounts.Length];
        var y = options.Margin;
        for (var rank = 0; rank < graph.Ranks.Count; rank++)
        {
            RankTops[rank] = y;
            y += graph.Ranks[rank].Select(vertex => graph.Vertices[vertex].Height).DefaultIfEmpty(0).Max();
            if (rank < trackCounts.Length)
            {
                gapTops[rank] = y;
                gapHeights[rank] = Math.Max(options.MinFloorGap, (trackCounts[rank] + 1) * options.TrackSpacing);
                y += gapHeights[rank];
            }
        }

        var routes = new Dictionary<Guid, IReadOnlyList<Point2D>>();
        foreach (var chain in graph.Chains)
        {
            var points = new List<Point2D>();
            foreach (var segment in chain.Segments)
            {
                var rank = graph.Vertices[graph.Segments[segment].Upper].Rank;
                var (top, bottom, track) = segmentTracks[segment];
                if (track < 0)
                {
                    points.Add(new Point2D(top, gapTops[rank] + gapHeights[rank] / 2));
                    continue;
                }
                var trackY = gapTops[rank] + (track + 1) * gapHeights[rank] / (trackCounts[rank] + 1);
                points.Add(new Point2D(top, trackY));
                points.Add(new Point2D(bottom, trackY));
            }
            routes[chain.EdgeId] = Simplify(points);
        }
        return routes;
    }

    /// <summary>
    /// Points d’attache : en bas d’une forme, rangés selon l’abscisse du sommet du dessous ; en haut, selon celle du
    /// sommet du dessus ; répartis régulièrement sur le bord. Un point de passage n’a qu’une abscisse.
    /// </summary>
    private (double[] TopPorts, double[] BottomPorts) AssignPorts()
    {
        var topPorts = new double[graph.Segments.Count];
        var bottomPorts = new double[graph.Segments.Count];
        for (var vertex = 0; vertex < graph.Vertices.Count; vertex++)
        {
            Spread(vertex, graph.Down[vertex], segment => graph.Segments[segment].Lower, bottomPorts);
            Spread(vertex, graph.Up[vertex], segment => graph.Segments[segment].Upper, topPorts);
        }
        return (topPorts, bottomPorts);
    }

    private void Spread(int vertex, List<int> segments, Func<int, int> neighbourOf, double[] ports)
    {
        var sorted = segments
            .OrderBy(segment => centers[neighbourOf(segment)])
            .ThenBy(segment => graph.Segments[segment].Chain)
            .ToList();
        var width = graph.Vertices[vertex].Width;
        var left = centers[vertex] - width / 2;
        for (var index = 0; index < sorted.Count; index++)
            ports[sorted[index]] = width == 0 ? centers[vertex] : left + width * (index + 1) / (sorted.Count + 1);
    }

    /// <summary>
    /// Piste de chaque morceau qui se décale (0 = la plus haute). Deux morceaux dont les pistes se recouvriraient
    /// prennent des pistes différentes. Parmi les morceaux qui vont vers la droite, celui qui part le plus à droite
    /// passe au-dessus ; vers la gauche, celui qui part le plus à gauche : leurs tronçons verticaux ne coupent ainsi
    /// pas la piste de l’autre.
    /// </summary>
    private static Dictionary<int, int> AssignTracks(List<ChannelSegment> channel)
    {
        var bending = channel.Where(segment => !segment.IsStraight).ToList();
        var ordered = bending.Where(segment => segment.GoesRight).OrderByDescending(segment => segment.Top)
            .Concat(bending.Where(segment => !segment.GoesRight).OrderBy(segment => segment.Top))
            .ToList();

        var tracks = new Dictionary<int, int>();
        var placed = new List<ChannelSegment>();
        foreach (var segment in ordered)
        {
            var overlapping = placed.Where(other => other.Overlaps(segment, Clearance)).ToList();
            var track = overlapping
                .Where(other => other.GoesRight == segment.GoesRight)
                .Select(other => tracks[other.Segment] + 1)
                .DefaultIfEmpty(0).Max();
            var taken = overlapping.Select(other => tracks[other.Segment]).ToHashSet();
            while (taken.Contains(track))
                track++;
            tracks[segment.Segment] = track;
            placed.Add(segment);
        }
        return tracks;
    }

    /// <summary>Retire les points doublés et les points intermédiaires alignés.</summary>
    private static List<Point2D> Simplify(List<Point2D> points)
    {
        var result = new List<Point2D>();
        foreach (var point in points)
        {
            if (result.Count > 0 && Near(result[^1], point))
                continue;
            if (result.Count >= 2 && Aligned(result[^2], result[^1], point))
                result[^1] = point;
            else
                result.Add(point);
        }
        return result;
    }

    private static bool Near(Point2D a, Point2D b) => Math.Abs(a.X - b.X) < 0.01 && Math.Abs(a.Y - b.Y) < 0.01;

    private static bool Aligned(Point2D a, Point2D b, Point2D c) =>
        (Math.Abs(a.X - b.X) < 0.01 && Math.Abs(b.X - c.X) < 0.01) ||
        (Math.Abs(a.Y - b.Y) < 0.01 && Math.Abs(b.Y - c.Y) < 0.01);
}
