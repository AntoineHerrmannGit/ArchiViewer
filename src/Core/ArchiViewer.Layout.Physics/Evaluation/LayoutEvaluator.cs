using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;
using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Evaluation;

/// <summary>
/// Évaluation exacte d’une disposition, avec le tracé des liens fourni (<see cref="IEdgeShapeBuilder"/> : le tracé
/// dessiné, ou le tracé de recherche de l’optimiseur), tous les liens calculés ensemble (écartement compris),
/// leurs réglages manuels étant effacés comme ils le seront après l’optimisation.
/// </summary>
internal sealed class LayoutEvaluator(LayoutModel model, IEdgeShapeBuilder edgeShapes, PhysicsLayoutOptions options)
{
    /// <summary>Points calculés le long d’une courbe de Bézier pour la remplacer par une ligne brisée.</summary>
    public const int CurveSamples = PathFlattening.CurveSamples;

    /// <summary>Réduction des formes (pixels) pour ne pas compter un lien qui frôle un bord.</summary>
    public const double ShapeInset = 2;

    /// <summary>Rayon (pixels) autour d’une forme commune à deux liens où leurs croisements ne comptent pas.</summary>
    public const double SharedEndTolerance = 8;

    public LayoutScore Evaluate() => Evaluate(out _);

    /// <summary>Évalue la disposition et renvoie les paires de liens qui se croisent (indices dans <see cref="LayoutModel.Links"/>).</summary>
    public LayoutScore Evaluate(out IReadOnlyList<(int First, int Second)> crossingPairs)
    {
        var rects = Enumerable.Range(0, model.Count).Select(model.GetRect).ToArray();
        var routes = BuildRoutes();
        var polylines = routes.Polylines;

        var (overlaps, spacingShortfall) = MeasureSpacing(rects);
        var labelOverlaps = FindLabelOverlaps(model, options, rects, routes.Labels);
        overlaps += labelOverlaps.Count;
        spacingShortfall += labelOverlaps.Sum(overlap => options.LabelClearance - overlap.Gap);
        var edgesThroughShapes = CountEdgesThroughShapes(rects, polylines);
        var pairs = FindCrossings(rects, polylines);
        var (groupPenalty, intrusions) = MeasureGroups(rects);
        var blockSpread = MeasureBlockSpread();
        var displacement = MeasureDisplacement();

        crossingPairs = pairs;
        var weighted =
            pairs.Count * options.CrossingWeight +
            spacingShortfall * options.SpacingWeight +
            groupPenalty * options.GroupWeight +
            intrusions * options.GroupIntrusionWeight +
            blockSpread * options.BlockSpreadWeight +
            displacement * options.DisplacementWeight;
        return new LayoutScore(overlaps, edgesThroughShapes, pairs.Count, weighted);
    }

    /// <summary>
    /// Tracé exact de chaque lien, sous forme de ligne brisée (vide si le tracé est impossible), et cadre de son
    /// libellé, centré sur le point calculé par <see cref="IEdgeShapeBuilder"/> comme à l’écran (null sans libellé).
    /// </summary>
    public LinkRoutes BuildRoutes()
    {
        var result = new List<Point2D>[model.Links.Count];
        var labels = new Rect2D?[model.Links.Count];
        var links = new EdgeLink[model.Links.Count];
        for (var index = 0; index < model.Links.Count; index++)
        {
            var link = model.Links[index];
            links[index] = new EdgeLink(link.Edge, model.PlacedNode(link.Source), model.PlacedNode(link.Target));
        }

        // Tous les liens d’un coup : le tracé dessiné écarte les liens qui arrivent au même endroit d’une forme.
        var obstacles = Enumerable.Range(0, model.Count).Select(model.PlacedNode).ToList();
        var shapes = edgeShapes.Arrange(links, null, obstacles).Shapes;
        for (var index = 0; index < model.Links.Count; index++)
        {
            if (shapes[index] is not { } shape)
            {
                result[index] = [];
                continue;
            }
            result[index] = PathFlattening.Flatten(shape.Figure);
            if (model.Links[index].LabelSize is { } size)
            {
                labels[index] = new Rect2D(
                    shape.LabelCenter.X - size.Width / 2, shape.LabelCenter.Y - size.Height / 2, size.Width, size.Height);
            }
        }
        return new LinkRoutes(result, labels);
    }

    /// <summary>Libellés qui recouvrent une forme (ou en sont trop près) : (indice du lien, forme, écart).</summary>
    public List<(int Link, int Body, double Gap)> FindLabelOverlaps()
    {
        var rects = Enumerable.Range(0, model.Count).Select(model.GetRect).ToArray();
        return FindLabelOverlaps(model, options, rects, BuildRoutes().Labels);
    }

    /// <summary>
    /// Libellés à moins de <see cref="PhysicsLayoutOptions.LabelClearance"/> d’une forme, quelle qu’elle soit
    /// (extrémités du lien comprises). Un lien entre une forme et un texte collé à elle est ignoré : ils se
    /// déplacent ensemble, aucune disposition ne changerait rien.
    /// </summary>
    public static List<(int Link, int Body, double Gap)> FindLabelOverlaps(
        LayoutModel model, PhysicsLayoutOptions options, Rect2D[] rects, Rect2D?[] labels)
    {
        var found = new List<(int, int, double)>();
        for (var index = 0; index < model.Links.Count; index++)
        {
            var link = model.Links[index];
            if (labels[index] is not { } label || model.MoveTogether(link.Source, link.Target))
                continue;
            for (var body = 0; body < model.Count; body++)
            {
                var gap = Geometry2D.Gap(label, rects[body]);
                if (gap < options.LabelClearance)
                    found.Add((index, body, gap));
            }
        }
        return found;
    }

    /// <summary>Chevauchements (paires de formes qui se recouvrent) et pixels manquants sous la marge.</summary>
    private (int Overlaps, double Shortfall) MeasureSpacing(Rect2D[] rects)
    {
        var overlaps = 0;
        var shortfall = 0.0;
        for (var first = 0; first < model.Count; first++)
        {
            for (var second = first + 1; second < model.Count; second++)
            {
                if (model.MoveTogether(first, second))
                    continue;
                var gap = Geometry2D.Gap(rects[first], rects[second]);
                if (gap < 0)
                    overlaps++;
                if (gap < options.Margin)
                    shortfall += options.Margin - gap;
            }
        }
        return (overlaps, shortfall);
    }

    /// <summary>
    /// Paires (lien, forme) où le lien entre dans une forme qui n’est ni sa source, ni une de ses cibles,
    /// ni un texte collé à l’une d’elles (un titre peut être traversé par le départ de son lien).
    /// </summary>
    private int CountEdgesThroughShapes(Rect2D[] rects, List<Point2D>[] polylines) =>
        FindEdgesThroughShapes(rects, polylines).Count;

    /// <summary>Liens qui passent sous une forme : (indice du lien, forme traversée, segment en cause).</summary>
    public List<(int Link, int Body, Point2D From, Point2D To)> FindEdgesThroughShapes()
    {
        var rects = Enumerable.Range(0, model.Count).Select(model.GetRect).ToArray();
        return FindEdgesThroughShapes(rects, BuildRoutes().Polylines);
    }

    /// <summary>
    /// Liens qui passent trop près d’une forme sans entrer dedans : à moins de
    /// <see cref="PhysicsLayoutOptions.EdgeShapeClearance"/> de son contour (mêmes formes ignorées que pour les liens
    /// qui passent sous une forme) : (indice du lien, forme, segment le plus proche en cause).
    /// </summary>
    public List<(int Link, int Body, Point2D From, Point2D To)> FindEdgesNearShapes()
    {
        var rects = Enumerable.Range(0, model.Count).Select(model.GetRect).ToArray();
        var polylines = BuildRoutes().Polylines;
        var through = FindEdgesThroughShapes(rects, polylines).Select(found => (found.Link, found.Body)).ToHashSet();
        var found = new List<(int, int, Point2D, Point2D)>();
        for (var index = 0; index < model.Links.Count; index++)
        {
            var polyline = polylines[index];
            if (Bounds(polyline) is not { } linkBounds)
                continue;

            var ends = model.Links[index].Ends.Select(end => model.Owner[end]).ToHashSet();
            for (var body = 0; body < model.Count; body++)
            {
                if (ends.Contains(model.Owner[body]) || through.Contains((index, body)))
                    continue;
                // Tri rapide : un losange s’agrandit de plus que la marge (ses côtés sont obliques).
                var reach = model.Nodes[body].Shape == DiagramShapeKind.Diamond
                    ? 3 * options.EdgeShapeClearance + Math.Max(rects[body].Width, rects[body].Height)
                    : options.EdgeShapeClearance;
                if (!linkBounds.Inflate(reach).IntersectsWith(rects[body]))
                    continue;
                for (var point = 1; point < polyline.Count; point++)
                {
                    if (Geometry2D.SegmentNearShape(
                            polyline[point - 1], polyline[point], rects[body], model.Nodes[body].Shape, options.EdgeShapeClearance))
                    {
                        found.Add((index, body, polyline[point - 1], polyline[point]));
                        break;
                    }
                }
            }
        }
        return found;
    }

    private List<(int Link, int Body, Point2D From, Point2D To)> FindEdgesThroughShapes(Rect2D[] rects, List<Point2D>[] polylines)
    {
        var found = new List<(int, int, Point2D, Point2D)>();
        for (var index = 0; index < model.Links.Count; index++)
        {
            var link = model.Links[index];
            var polyline = polylines[index];
            if (Bounds(polyline) is not { } linkBounds)
                continue;

            // Le lien a le droit de toucher ses extrémités (et les textes collés à elles).
            var ends = link.Ends.Select(end => model.Owner[end]).ToHashSet();
            for (var body = 0; body < model.Count; body++)
            {
                if (!linkBounds.IntersectsWith(rects[body]) || ends.Contains(model.Owner[body]))
                    continue;
                if (FirstEnteringSegment(polyline, rects[body], model.Nodes[body].Shape) is { } segment)
                    found.Add((index, body, segment.From, segment.To));
            }
        }
        return found;
    }

    private static (Point2D From, Point2D To)? FirstEnteringSegment(List<Point2D> polyline, Rect2D bounds, DiagramShapeKind shape)
    {
        for (var point = 1; point < polyline.Count; point++)
        {
            if (Geometry2D.SegmentEntersShape(polyline[point - 1], polyline[point], bounds, shape, ShapeInset))
                return (polyline[point - 1], polyline[point]);
        }
        return null;
    }

    /// <summary>
    /// Ligne brisée prolongée à chaque bout jusqu’au contour de sa forme : un lien s’arrête à
    /// <see cref="NodeOutline.ArrowGap"/> du contour, et un autre lien qui passe dans cet intervalle, entre la pointe
    /// de la flèche et la forme, le croise à l’écran.
    /// </summary>
    private static List<Point2D> ToContour(List<Point2D> polyline)
    {
        if (polyline.Count < 2)
            return polyline;
        var extended = new List<Point2D>(polyline);
        extended[0] = Extend(polyline[1], polyline[0]);
        extended[^1] = Extend(polyline[^2], polyline[^1]);
        return extended;
    }

    /// <summary>Point <paramref name="end"/> repoussé de l’écart au contour (plus 1 px), dans le sens du segment.</summary>
    private static Point2D Extend(Point2D from, Point2D end)
    {
        var (dx, dy) = (end.X - from.X, end.Y - from.Y);
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 1e-9)
            return end;
        var extra = NodeOutline.ArrowGap + 1;
        return new Point2D(end.X + dx / length * extra, end.Y + dy / length * extra);
    }

    /// <summary>
    /// Croisements visibles à l’écran : chaque lien est prolongé jusqu’au contour de ses formes (<see cref="ToContour"/>),
    /// si bien qu’un lien qui passe entre la pointe d’une flèche et sa forme la croise. La recherche compte sans ce
    /// prolongement (plus rapide, et suffisant pour démêler) ; le bilan et le dégagement final comptent avec.
    /// </summary>
    public int CountVisibleCrossings()
    {
        var rects = Enumerable.Range(0, model.Count).Select(model.GetRect).ToArray();
        return FindCrossings(rects, BuildRoutes().Polylines.Select(ToContour).ToArray()).Count;
    }

    /// <summary>
    /// Paires de liens qui se croisent (comptées une fois par paire). Un croisement situé sur une forme commune
    /// aux deux liens ne compte pas : deux liens qui partent de la même forme se rejoignent naturellement.
    /// </summary>
    private List<(int First, int Second)> FindCrossings(Rect2D[] rects, List<Point2D>[] polylines)
    {
        var pairs = new List<(int, int)>();
        var bounds = polylines.Select(Bounds).ToArray();
        for (var first = 0; first < model.Links.Count; first++)
        {
            for (var second = first + 1; second < model.Links.Count; second++)
            {
                if (bounds[first] is not { } firstBounds || bounds[second] is not { } secondBounds ||
                    !firstBounds.IntersectsWith(secondBounds))
                    continue;

                var shared = model.Links[first].Ends.Intersect(model.Links[second].Ends).Select(end => rects[end]).ToArray();
                if (Cross(polylines[first], polylines[second], shared))
                    pairs.Add((first, second));
            }
        }
        return pairs;
    }

    private static bool Cross(List<Point2D> a, List<Point2D> b, Rect2D[] sharedEnds)
    {
        for (var i = 1; i < a.Count; i++)
        {
            for (var j = 1; j < b.Count; j++)
            {
                if (!Geometry2D.SegmentsCross(a[i - 1], a[i], b[j - 1], b[j], out var crossing))
                    continue;
                if (!sharedEnds.Any(rect => Geometry2D.Contains(rect, crossing, SharedEndTolerance)))
                    return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Groupes « distinguables » : pour chaque groupe, la distance moyenne entre ses membres doit rester
    /// inférieure à la distance moyenne de ses membres à la forme étrangère la plus proche.
    /// La pénalité est l’excès éventuel (en pixels). S’y ajoute le nombre de formes étrangères posées
    /// dans le rectangle qui englobe le groupe.
    /// </summary>
    private (double Penalty, int Intrusions) MeasureGroups(Rect2D[] rects)
    {
        var penalty = 0.0;
        var intrusions = 0;
        for (var group = 0; group < model.GroupCount; group++)
        {
            var members = Enumerable.Range(0, model.Count).Where(index => model.GroupIndex[index] == group).ToArray();
            if (members.Length < 2)
                continue;
            var memberOwners = members.Select(member => model.Owner[member]).ToHashSet();
            var strangers = Enumerable.Range(0, model.Count)
                .Where(index => model.GroupIndex[index] != group && !memberOwners.Contains(model.Owner[index]))
                .ToArray();

            var pairDistances = 0.0;
            var pairCount = 0;
            for (var first = 0; first < members.Length; first++)
            {
                for (var second = first + 1; second < members.Length; second++)
                {
                    pairDistances += Distance(members[first], members[second]);
                    pairCount++;
                }
            }
            var intra = pairDistances / pairCount;

            if (strangers.Length > 0)
            {
                var inter = members.Average(member => strangers.Min(stranger => Distance(member, stranger)));
                penalty += Math.Max(0, intra - inter);
            }

            var area = members.Select(member => rects[member]).Aggregate((first, second) => first.Union(second));
            intrusions += strangers.Count(stranger => Geometry2D.Gap(area, rects[stranger]) < 0);
        }
        return (penalty, intrusions);
    }

    /// <summary>
    /// Étalement des familles (matrice d’adjacence) : pour chaque forme, la distance à laquelle elle dépasse
    /// le rayon naturel de sa famille (<see cref="NaturalRadius"/>). Une famille assez compacte ne coûte rien :
    /// on ne pousse pas à tasser un diagramme déjà lisible.
    /// </summary>
    private double MeasureBlockSpread()
    {
        var blocks = model.BlockIndex.Where(block => block >= 0).Distinct();
        var spread = 0.0;
        foreach (var block in blocks)
        {
            var members = Enumerable.Range(0, model.Count).Where(index => model.BlockIndex[index] == block).ToArray();
            var centerX = members.Average(member => model.CenterX[member]);
            var centerY = members.Average(member => model.CenterY[member]);
            var radius = NaturalRadius(members.Length, options);
            spread += members.Sum(member =>
                Math.Max(0, Math.Sqrt(Square(model.CenterX[member] - centerX) + Square(model.CenterY[member] - centerY)) - radius));
        }
        return spread;
    }

    /// <summary>Rayon « naturel » d’une famille de n formes : celui de n formes espacées d’un lien au repos, à peu près.</summary>
    public static double NaturalRadius(int memberCount, PhysicsLayoutOptions options) =>
        options.LinkRestLength * Math.Sqrt(memberCount);

    /// <summary>
    /// Éloignement des formes par rapport au départ, sans compter une translation d’ensemble
    /// (le diagramme entier peut glisser : sa disposition, elle, ne change pas).
    /// </summary>
    private double MeasureDisplacement()
    {
        var shiftX = 0.0;
        var shiftY = 0.0;
        for (var index = 0; index < model.Count; index++)
        {
            shiftX += model.CenterX[index] - model.InitialX[index];
            shiftY += model.CenterY[index] - model.InitialY[index];
        }
        shiftX /= model.Count;
        shiftY /= model.Count;

        var total = 0.0;
        for (var index = 0; index < model.Count; index++)
        {
            total += Math.Sqrt(
                Square(model.CenterX[index] - model.InitialX[index] - shiftX) +
                Square(model.CenterY[index] - model.InitialY[index] - shiftY));
        }
        return total;
    }

    private double Distance(int first, int second) =>
        Math.Sqrt(Square(model.CenterX[first] - model.CenterX[second]) + Square(model.CenterY[first] - model.CenterY[second]));

    private static double Square(double value) => value * value;

    private static Rect2D? Bounds(List<Point2D> polyline)
    {
        Rect2D? bounds = null;
        foreach (var point in polyline)
            bounds = bounds is { } current ? current.Union(point) : new Rect2D(point.X, point.Y, 0, 0);
        return bounds;
    }
}
