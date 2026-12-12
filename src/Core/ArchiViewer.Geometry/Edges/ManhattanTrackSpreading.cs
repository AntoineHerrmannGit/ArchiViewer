using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Séparation des pistes des liens Manhattan en Z qui partagent une forme et se superposeraient : à moins de
/// <see cref="Spacing"/> l’une de l’autre, dans le même sens, sur une partie commune. Comme l’arbre de dépendances,
/// chaque lien reçoit sa propre piste, dans l’ordre qui croise le moins les autres liens du groupe. Une piste réglée
/// (coins posés par l’utilisateur, un déplacement ou une mise en page) ne bouge pas : les autres l’évitent.
/// </summary>
public static class ManhattanTrackSpreading
{
    /// <summary>Écart visé entre deux pistes voisines (pixels).</summary>
    public const double Spacing = 28;

    /// <summary>Distance gardée entre une piste et une forme.</summary>
    private const double Clearance = ManhattanPaths.ExitLength;

    /// <summary>Au-delà, l’ordre n’est plus cherché parmi toutes les permutations.</summary>
    private const int MaximumSearched = 5;

    /// <summary>Places proposées en plus quand des pistes fixes sont dans le groupe.</summary>
    private const int ExtraPlaces = 2;

    /// <summary>Décalage de piste de chaque lien (0 : inchangée).</summary>
    public static double[] Compute(IReadOnlyList<EdgeLink> links, IReadOnlyList<EdgeShape?> shapes, IReadOnlyList<EdgeEndOffsets> offsets)
    {
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(shapes);
        ArgumentNullException.ThrowIfNull(offsets);
        var result = new double[links.Count];
        var lanes = new List<TrackLane>();
        for (var index = 0; index < links.Count; index++)
        {
            if (shapes[index] is not null && links[index].Edge.Routing == EdgeRouting.Manhattan
                && Lane(index, links[index], offsets[index]) is { } lane)
                lanes.Add(lane);
        }

        foreach (var group in Groups(lanes))
        {
            foreach (var (lane, position) in Place(group))
                result[lane.Link] = offsets[lane.Link].Track + position - lane.Position;
        }
        return result;
    }

    /// <summary>Piste d’un lien en Z (deux coins sur une même ligne), ou null pour un autre tracé.</summary>
    private static TrackLane? Lane(int index, EdgeLink link, EdgeEndOffsets offsets)
    {
        // Seuls les Z ont une piste : un chemin choisi qui n’est pas un Z (U, L, détours) garde la sienne.
        if (offsets.Path is { } path && !ManhattanPaths.AreOpposite(path))
            return null;
        var route = ManhattanEdgeRouter.CreateRoute(link.Edge, link.Source, link.Target, offsets);
        if (route.Waypoints is not { Count: 2 } corners)
            return null;
        var (first, second) = (corners[0], corners[1]);
        var horizontal = Math.Abs(first.Y - second.Y) < 0.01;
        if (!horizontal && Math.Abs(first.X - second.X) >= 0.01)
            return null;

        var (source, target) = (NodeGeometry.GetBounds(link.Source), NodeGeometry.GetBounds(link.Target));
        var (sourceLow, sourceHigh, targetLow, targetHigh) = horizontal
            ? (source.Top, source.Bottom, target.Top, target.Bottom)
            : (source.Left, source.Right, target.Left, target.Right);
        var (low, high) = sourceHigh <= targetLow ? (sourceHigh + Clearance, targetLow - Clearance)
            : targetHigh <= sourceLow ? (targetHigh + Clearance, sourceLow - Clearance)
            : (double.NaN, double.NaN);
        var position = horizontal ? first.Y : first.X;
        var (along1, along2) = horizontal ? (first.X, second.X) : (first.Y, second.Y);
        var isFixed = link.Edge.HasWaypoints || double.IsNaN(low) || high < low;
        return new TrackLane(
            index, horizontal, position, Math.Min(along1, along2), Math.Max(along1, along2),
            isFixed ? position : low, isFixed ? position : high, isFixed,
            [route.Start, first, second, route.End], [link.Source.Id, link.Target.Id]);
    }

    /// <summary>Groupes de pistes qui se superposeraient de proche en proche, avec au moins une piste libre.</summary>
    private static IEnumerable<List<TrackLane>> Groups(List<TrackLane> lanes)
    {
        var parent = Enumerable.Range(0, lanes.Count).ToArray();
        int Find(int index) => parent[index] == index ? index : parent[index] = Find(parent[index]);
        for (var first = 0; first < lanes.Count; first++)
        {
            for (var second = first + 1; second < lanes.Count; second++)
            {
                if (Overlap(lanes[first], lanes[second]))
                    parent[Find(first)] = Find(second);
            }
        }
        return Enumerable.Range(0, lanes.Count)
            .GroupBy(Find)
            .Select(group => group.Select(index => lanes[index]).ToList())
            .Where(group => group.Count > 1 && group.Any(lane => !lane.Fixed));
    }

    private static bool Overlap(TrackLane first, TrackLane second) =>
        first.Horizontal == second.Horizontal
        && first.Nodes.Intersect(second.Nodes).Any()
        && Math.Abs(first.Position - second.Position) < Spacing - 1e-9
        && Math.Min(first.SpanHigh, second.SpanHigh) - Math.Max(first.SpanLow, second.SpanLow) > 0.01;

    /// <summary>Positions des pistes libres d’un groupe, dans l’ordre qui croise le moins.</summary>
    private static IEnumerable<(TrackLane Lane, double Position)> Place(List<TrackLane> group)
    {
        var free = group.Where(lane => !lane.Fixed).OrderBy(lane => lane.Link).ToList();
        var fixedLanes = group.Where(lane => lane.Fixed).ToList();
        var (low, high) = (free.Max(lane => lane.Low), free.Min(lane => lane.High));
        if (high < low)
            yield break;
        var centre = Math.Clamp(free.Average(lane => lane.Position), low, high);

        var places = new List<double>();
        if (fixedLanes.Count == 0)
        {
            var half = Math.Min(centre - low, high - centre);
            var step = Math.Min(Spacing, 2 * half / (free.Count - 1));
            for (var index = 0; index < free.Count; index++)
                places.Add(centre + (index - (free.Count - 1) / 2.0) * step);
        }
        else
        {
            // Places libres les plus proches du centre, tous les demi-écarts, loin des pistes fixes et entre elles ;
            // deux de plus que nécessaire, pour pouvoir contourner une piste fixe plutôt que la croiser.
            var taken = fixedLanes.Select(lane => lane.Position).ToList();
            for (var rank = 0; places.Count < free.Count + ExtraPlaces; rank++)
            {
                var offset = rank * Spacing / 2;
                if (centre - offset < low - 1e-9 && centre + offset > high + 1e-9)
                    break;
                foreach (var place in rank == 0 ? [centre] : new[] { centre + offset, centre - offset })
                {
                    if (place >= low - 1e-9 && place <= high + 1e-9
                        && taken.All(other => Math.Abs(other - place) >= Spacing - 1e-9))
                    {
                        places.Add(place);
                        taken.Add(place);
                    }
                }
            }
            if (places.Count < free.Count)
                yield break;
        }

        var chosen = BestAssignment(free, fixedLanes, places, centre);
        for (var index = 0; index < free.Count; index++)
            yield return (free[index], chosen[index]);
    }

    /// <summary>
    /// Place de chaque piste libre, prise parmi <paramref name="places"/> sans doublon : le moins de croisements dans le
    /// groupe, puis le plus près du centre ; à égalité, la première trouvée, ce qui garde le résultat déterministe.
    /// </summary>
    private static double[] BestAssignment(List<TrackLane> free, List<TrackLane> fixedLanes, List<double> places, double centre)
    {
        var sorted = places.OrderBy(place => place).ToList();
        if (free.Count > MaximumSearched)
            return sorted.Take(free.Count).ToArray();

        var fixedPaths = fixedLanes.Select(lane => lane.Points).ToList();
        double[]? best = null;
        var (bestCrossings, bestDistance) = (int.MaxValue, double.MaxValue);
        foreach (var assignment in Arrangements(sorted, free.Count))
        {
            var paths = new List<Point2D[]>(fixedPaths);
            for (var index = 0; index < assignment.Length; index++)
                paths.Add(Moved(free[index], assignment[index]));
            var crossings = Crossings(paths);
            var distance = assignment.Sum(place => Math.Abs(place - centre));
            if (crossings < bestCrossings || (crossings == bestCrossings && distance < bestDistance - 1e-9))
                (best, bestCrossings, bestDistance) = (assignment, crossings, distance);
        }
        return best!;
    }

    /// <summary>Suites de <paramref name="count"/> places distinctes, dans tous les ordres.</summary>
    private static IEnumerable<double[]> Arrangements(List<double> places, int count)
    {
        if (count == 0)
        {
            yield return [];
            yield break;
        }
        for (var index = 0; index < places.Count; index++)
        {
            var rest = places.Where((_, position) => position != index).ToList();
            foreach (var tail in Arrangements(rest, count - 1))
                yield return [places[index], .. tail];
        }
    }

    private static Point2D[] Moved(TrackLane lane, double position)
    {
        Point2D Shift(Point2D point) => lane.Horizontal ? point with { Y = position } : point with { X = position };
        return [lane.Points[0], Shift(lane.Points[1]), Shift(lane.Points[2]), lane.Points[3]];
    }

    /// <summary>Croisements et chevauchements entre les tracés (segments horizontaux ou verticaux).</summary>
    private static int Crossings(List<Point2D[]> paths)
    {
        var count = 0;
        for (var first = 0; first < paths.Count; first++)
        {
            for (var second = first + 1; second < paths.Count; second++)
            {
                for (var a = 1; a < paths[first].Length; a++)
                {
                    for (var b = 1; b < paths[second].Length; b++)
                    {
                        if (Touch(paths[first][a - 1], paths[first][a], paths[second][b - 1], paths[second][b]))
                            count++;
                    }
                }
            }
        }
        return count;
    }

    /// <summary>
    /// Vrai si deux segments horizontaux ou verticaux se croisent à l’intérieur de l’un et de l’autre, ou se
    /// superposent sur une longueur.
    /// </summary>
    private static bool Touch(Point2D a1, Point2D a2, Point2D b1, Point2D b2)
    {
        const double epsilon = 0.01;
        var aHorizontal = Math.Abs(a1.Y - a2.Y) < epsilon;
        var bHorizontal = Math.Abs(b1.Y - b2.Y) < epsilon;
        static bool Inside(double value, double end1, double end2) =>
            value > Math.Min(end1, end2) + epsilon && value < Math.Max(end1, end2) - epsilon;
        if (aHorizontal != bHorizontal)
        {
            var (horizontal1, horizontal2, vertical1, vertical2) = aHorizontal ? (a1, a2, b1, b2) : (b1, b2, a1, a2);
            return Inside(vertical1.X, horizontal1.X, horizontal2.X) && Inside(horizontal1.Y, vertical1.Y, vertical2.Y);
        }
        if (aHorizontal)
        {
            return Math.Abs(a1.Y - b1.Y) < epsilon
                && Math.Min(Math.Max(a1.X, a2.X), Math.Max(b1.X, b2.X)) - Math.Max(Math.Min(a1.X, a2.X), Math.Min(b1.X, b2.X)) > epsilon;
        }
        return Math.Abs(a1.X - b1.X) < epsilon
            && Math.Min(Math.Max(a1.Y, a2.Y), Math.Max(b1.Y, b2.Y)) - Math.Max(Math.Min(a1.Y, a2.Y), Math.Min(b1.Y, b2.Y)) > epsilon;
    }
}
