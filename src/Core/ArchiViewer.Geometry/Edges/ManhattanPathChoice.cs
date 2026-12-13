using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Choix du chemin des liens Manhattan automatiques : un lien qui passe sous une forme ou croise d’autres liens essaie
/// les autres chemins (<see cref="ManhattanPaths"/> : I, Z, L, U, trois ou quatre coins). Le meilleur est gardé s’il
/// réduit ses défauts, dans l’ordre : formes traversées, puis croisements ; à défauts égaux, le moins de coins, puis le
/// plus court. Un lien dont une sortie droite fait moins de <see cref="ManhattanPaths.ExitLength"/> (formes très
/// proches) prend aussi le meilleur chemin qui la respecte, pourvu qu’il n’ajoute aucun défaut. Sans défaut à retirer,
/// le lien garde son tracé par défaut. Plusieurs tours, car un nouveau chemin peut en débloquer un autre.
/// </summary>
internal static class ManhattanPathChoice
{
    /// <summary>Tours au plus sur l’ensemble des liens.</summary>
    private const int Passes = 3;

    /// <summary>
    /// Choisit les chemins ; vrai si l’un a changé (<paramref name="offsets"/> et <paramref name="shapes"/> sont alors à
    /// jour pour les liens changés, mais l’écartement est à refaire).
    /// </summary>
    public static bool Apply(
        TraceCache traces, IReadOnlyList<EdgeLink> links, EdgeShape?[] shapes, EdgeEndOffsets[] offsets,
        IReadOnlyList<DiagramNode> obstacles)
    {
        var lines = new List<Point2D>?[links.Count];
        var boxes = new Rect2D?[links.Count];
        for (var index = 0; index < links.Count; index++)
            (lines[index], boxes[index]) = traces.Trace(shapes[index]);

        // Nombre de changements de chemin, et sa valeur au dernier essai de chaque lien : un lien essayé depuis le dernier
        // changement prendrait la même décision (rien n’a bougé autour de lui), il n’est pas réessayé.
        var changes = 0;
        var triedAt = new int[links.Count];
        Array.Fill(triedAt, -1);

        var changed = false;
        for (var pass = 0; pass < Passes; pass++)
        {
            var improved = false;
            for (var index = 0; index < links.Count; index++)
            {
                var link = links[index];
                if (link.Edge.Routing != EdgeRouting.Manhattan || link.Edge.HasWaypoints || link.Source.Id == link.Target.Id
                    || shapes[index] is not { } shape || lines[index] is not { } line || boxes[index] is not { } box
                    || triedAt[index] == changes)
                    continue;
                triedAt[index] = changes;
                var current = Faults(traces, index, link, line, box, links, lines, boxes, obstacles, null)!.Value;
                var shortExit = HasShortExit(link, line);
                if (current == (0, 0) && !shortExit)
                    continue;

                var currentPath = PathOf(shape);
                (EdgeEndOffsets Offsets, EdgeShape Shape, List<Point2D> Line, Rect2D Box, (int, int) Faults, int Corners, double Length)? best = null;
                foreach (var path in ManhattanPaths.All)
                {
                    if (path == currentPath || !AnchoredRoutes.IsAllowed(link.Edge, path))
                        continue;
                    var trial = offsets[index] with
                    {
                        Path = path,
                        Track = 0,
                        Source = path.Source == currentPath.Source ? offsets[index].Source : default,
                        Target = path.Target == currentPath.Target ? offsets[index].Target : default,
                    };
                    if (traces.Get(index, trial) is not { } candidate || PathOf(candidate.Shape) != path)
                        continue;
                    var (corners, length) = (candidate.Line.Count - 2, PolylineMath.GetLength(candidate.Line));

                    // Seul compte un chemin qui serait gardé (moins de défauts que le tracé actuel, ou autant pour une
                    // sortie trop courte) et qui battrait le meilleur essai : le compte s’arrête dès qu’il les dépasse.
                    var limit = shortExit ? current : Before(current);
                    if (best is { } leader)
                    {
                        var bound = (corners, length).CompareTo((leader.Corners, leader.Length)) < 0 ? leader.Faults : Before(leader.Faults);
                        limit = limit is { } value && bound is { } other ? (value.CompareTo(other) <= 0 ? value : other) : null;
                    }
                    if (limit is null ||
                        Faults(traces, index, link, candidate.Line, candidate.Box, links, lines, boxes, obstacles, limit) is not { } faults)
                        continue;
                    if (best is null || (faults, corners, length).CompareTo((best.Value.Faults, best.Value.Corners, best.Value.Length)) < 0)
                        best = (trial, candidate.Shape, candidate.Line, candidate.Box, faults, corners, length);
                }

                if (best is { } kept && (kept.Faults.CompareTo(current) < 0 || (shortExit && kept.Faults.CompareTo(current) <= 0)))
                {
                    (offsets[index], shapes[index], lines[index], boxes[index]) = (kept.Offsets, kept.Shape, kept.Line, kept.Box);
                    improved = changed = true;
                    changes++;
                }
            }
            if (!improved)
                break;
        }
        return changed;
    }

    /// <summary>Côtés de départ et d’arrivée d’un tracé.</summary>
    public static ManhattanPath PathOf(EdgeShape shape)
    {
        var figure = shape.Figure;
        var start = figure.Start;
        var end = figure.Segments.Count > 0 ? figure.Segments[^1].End : start;
        var (first, last) = EdgeShapeAssembler.GetArrowDirections(figure);
        return new ManhattanPath(ManhattanPaths.SideOf(first - start), ManhattanPaths.SideOf(last - end));
    }

    /// <summary>
    /// Vrai si le premier ou le dernier coin est à moins de <see cref="ManhattanPaths.ExitLength"/> de sa forme (mesuré
    /// sur son rectangle englobant). Un lien droit n’a pas de coin.
    /// </summary>
    private static bool HasShortExit(EdgeLink link, List<Point2D> line)
    {
        if (line.Count < 3)
            return false;
        static double Distance(Rect2D bounds, Point2D point) =>
            Math.Max(Math.Max(bounds.Left - point.X, point.X - bounds.Right), Math.Max(bounds.Top - point.Y, point.Y - bounds.Bottom));
        const double tolerance = 0.5;
        return Distance(NodeGeometry.GetBounds(link.Source), line[1]) < ManhattanPaths.ExitLength - tolerance
            || Distance(NodeGeometry.GetBounds(link.Target), line[^2]) < ManhattanPaths.ExitLength - tolerance;
    }

    /// <summary>
    /// Défauts d’un lien : formes traversées, puis croisements avec les autres liens. Avec <paramref name="limit"/>, le
    /// compte s’arrête et renvoie null dès que les défauts la dépassent (ordre : formes, puis croisements).
    /// </summary>
    private static (int Shapes, int Crossings)? Faults(
        TraceCache traces, int index, EdgeLink link, List<Point2D> line, Rect2D box, IReadOnlyList<EdgeLink> links,
        List<Point2D>?[] lines, Rect2D?[] boxes, IReadOnlyList<DiagramNode> obstacles, (int Shapes, int Crossings)? limit)
    {
        var shapes = traces.ShapesCrossed(link, line, box, obstacles);
        var maximum = int.MaxValue;
        if (limit is { } bound)
        {
            if (shapes > bound.Shapes)
                return null;
            if (shapes == bound.Shapes)
                maximum = bound.Crossings;
        }
        var crossings = 0;
        for (var other = 0; other < links.Count; other++)
        {
            if (other != index && lines[other] is { } otherLine && boxes[other] is { } otherBox &&
                traces.Cross(index, line, box, other, otherLine, otherBox) && ++crossings > maximum)
                return null;
        }
        return (shapes, crossings);
    }

    /// <summary>Défauts juste inférieurs (null s’il n’y en a pas : aucun défaut).</summary>
    private static (int Shapes, int Crossings)? Before((int Shapes, int Crossings) faults) =>
        faults.Crossings > 0 ? (faults.Shapes, faults.Crossings - 1)
        : faults.Shapes > 0 ? (faults.Shapes - 1, int.MaxValue)
        : null;
}
