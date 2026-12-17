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
    /// <summary>Vrai avec le tracé de recherche de l’optimiseur.</summary>
    private readonly bool isSearch = ReferenceEquals(edgeShapes.SearchShapes, edgeShapes);

    /// <summary>Points calculés le long d’une courbe de Bézier pour la remplacer par une ligne brisée.</summary>
    public const int CurveSamples = PathFlattening.CurveSamples;

    public LayoutScore Evaluate() => Evaluate(BuildRoutes(), out _);

    /// <summary>Note de la disposition, avec des tracés déjà calculés pour elle (<see cref="BuildRoutes"/>).</summary>
    public LayoutScore Evaluate(LinkRoutes routes) => Evaluate(routes, out _);

    /// <summary>Évalue la disposition et renvoie les paires de liens qui se croisent (indices dans <see cref="LayoutModel.Links"/>).</summary>
    public LayoutScore Evaluate(out IReadOnlyList<(int First, int Second)> crossingPairs) => Evaluate(BuildRoutes(), out crossingPairs);

    private LayoutScore Evaluate(LinkRoutes routes, out IReadOnlyList<(int First, int Second)> crossingPairs)
    {
        var rects = Enumerable.Range(0, model.Count).Select(model.GetRect).ToArray();
        var polylines = routes.Polylines;

        var (overlaps, spacingShortfall) = MeasureSpacing(rects);
        var labelOverlaps = FindLabelOverlaps(model, options, rects, routes.Labels);
        overlaps += labelOverlaps.Count;
        spacingShortfall += labelOverlaps.Sum(overlap => options.LabelClearance - overlap.Gap);
        // Le tracé de recherche n’écarte pas les libellés : leurs recouvrements n’y comptent pas.
        var labelPairs = isSearch ? [] : FindLabelPairs(routes.Labels);
        overlaps += labelPairs.Count;
        spacingShortfall += labelPairs.Sum(pair => -pair.Gap);
        var edgesThroughShapes = CountEdgesThroughShapes(rects, polylines);
        var pairs = FindCrossings(rects, polylines);
        var superposed = FindCrossings(rects, polylines, overlaps: true).Count;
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
        return new LayoutScore(overlaps, edgesThroughShapes, pairs.Count, weighted, superposed);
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

    /// <summary>
    /// Libellés qui se recouvrent entre eux (le dessin les écarte déjà quand il le peut,
    /// <see cref="EdgeLabelSpreading"/>) : (premier lien, second lien, écart négatif).
    /// </summary>
    public static List<(int First, int Second, double Gap)> FindLabelPairs(Rect2D?[] labels)
    {
        var found = new List<(int, int, double)>();
        for (var first = 0; first < labels.Length; first++)
        {
            if (labels[first] is not { } a)
                continue;
            for (var second = first + 1; second < labels.Length; second++)
            {
                if (labels[second] is { } b && Geometry2D.Gap(a, b) is var gap && gap < 0)
                    found.Add((first, second, gap));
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
    public List<(int Link, int Body, Point2D From, Point2D To)> FindEdgesNearShapes() => FindEdgesNearShapes(BuildRoutes());

    /// <summary>Liens trop près d’une forme, avec des tracés déjà calculés pour la disposition.</summary>
    public List<(int Link, int Body, Point2D From, Point2D To)> FindEdgesNearShapes(LinkRoutes routes)
    {
        var rects = Enumerable.Range(0, model.Count).Select(model.GetRect).ToArray();
        var polylines = routes.Polylines;
        var through = FindEdgesThroughShapes(rects, polylines).Select(found => (found.Link, found.Body)).ToHashSet();
        var found = new List<(int, int, Point2D, Point2D)>();
        for (var index = 0; index < model.Links.Count; index++)
        {
            var polyline = polylines[index];
            if (PolylineMath.GetBounds(polyline) is not { } linkBounds)
                continue;
            for (var body = 0; body < model.Count; body++)
            {
                if (IsOwnEnd(model.Links[index], body) || through.Contains((index, body)))
                    continue;
                var shape = model.Nodes[body].Shape;
                var clearance = options.EdgeShapeClearance;
                var point = LinkFaults.FirstSegmentNear(
                    polyline, linkBounds, rects[body], shape, clearance, LinkFaults.NearReach(rects[body], shape, clearance));
                if (point >= 0)
                    found.Add((index, body, polyline[point - 1], polyline[point]));
            }
        }
        return found;
    }

    private List<(int Link, int Body, Point2D From, Point2D To)> FindEdgesThroughShapes(Rect2D[] rects, List<Point2D>[] polylines)
    {
        var found = new List<(int, int, Point2D, Point2D)>();
        for (var index = 0; index < model.Links.Count; index++)
        {
            var polyline = polylines[index];
            if (PolylineMath.GetBounds(polyline) is not { } linkBounds)
                continue;
            // Le lien a le droit de toucher ses extrémités (et les textes collés à elles).
            for (var body = 0; body < model.Count; body++)
            {
                if (IsOwnEnd(model.Links[index], body))
                    continue;
                var point = LinkFaults.FirstSegmentInside(polyline, linkBounds, rects[body], model.Nodes[body].Shape);
                if (point >= 0)
                    found.Add((index, body, polyline[point - 1], polyline[point]));
            }
        }
        return found;
    }

    /// <summary>Vrai si la forme est une extrémité du lien, ou un texte collé à l’une d’elles.</summary>
    private bool IsOwnEnd(LayoutLink link, int body)
    {
        var owner = model.Owner[body];
        return model.Owner[link.Source] == owner || model.Owner[link.Target] == owner;
    }


    /// <summary>
    /// Croisements visibles à l’écran : chaque lien est prolongé jusqu’au contour de ses formes (écart <see cref="NodeOutline.ArrowGap"/> plus 1 px),
    /// si bien qu’un lien qui passe entre la pointe d’une flèche et sa forme la croise. La recherche compte sans ce
    /// prolongement (plus rapide, et suffisant pour démêler) ; le bilan et le dégagement final comptent avec.
    /// </summary>
    public int CountVisibleCrossings() => CountVisibleCrossings(BuildRoutes());

    /// <summary>Croisements visibles, avec des tracés déjà calculés pour la disposition.</summary>
    public int CountVisibleCrossings(LinkRoutes routes)
    {
        var rects = Enumerable.Range(0, model.Count).Select(model.GetRect).ToArray();
        return FindCrossings(rects, routes.Polylines.Select(line => PolylineMath.ExtendEnds(line, NodeOutline.ArrowGap + 1)).ToArray()).Count;
    }

    /// <summary>
    /// Paires de liens qui se croisent (comptées une fois par paire). Un croisement situé sur une forme commune
    /// aux deux liens ne compte pas : deux liens qui partent de la même forme se rejoignent naturellement. Avec
    /// <paramref name="overlaps"/>, paires de liens qui se superposent (<see cref="LinkFaults.Overlap"/>), à la même
    /// condition ; avec le tracé de recherche, qui part du bord vers l’autre centre sans écarter les liens d’une même
    /// forme, seulement les paires sans forme commune (les autres ne seront pas superposées une fois dessinées).
    /// </summary>
    private List<(int First, int Second)> FindCrossings(Rect2D[] rects, List<Point2D>[] polylines, bool overlaps = false)
    {
        var pairs = new List<(int, int)>();
        var bounds = new Rect2D?[polylines.Length];
        for (var index = 0; index < polylines.Length; index++)
            bounds[index] = PolylineMath.GetBounds(polylines[index]);
        Span<Rect2D> shared = stackalloc Rect2D[2];
        for (var first = 0; first < model.Links.Count; first++)
        {
            if (bounds[first] is not { } firstBounds)
                continue;
            var (a, b) = (model.Links[first].Source, model.Links[first].Target);
            for (var second = first + 1; second < model.Links.Count; second++)
            {
                if (bounds[second] is not { } secondBounds)
                    continue;
                var (c, d) = (model.Links[second].Source, model.Links[second].Target);
                var count = 0;
                if (overlaps && isSearch && (a == c || a == d || b == c || b == d))
                    continue;
                if (a == c || a == d)
                    shared[count++] = rects[a];
                if (b != a && (b == c || b == d))
                    shared[count++] = rects[b];
                if (overlaps
                        ? LinkFaults.Overlap(polylines[first], firstBounds, polylines[second], secondBounds, shared[..count])
                        : LinkFaults.Cross(polylines[first], firstBounds, polylines[second], secondBounds, shared[..count]))
                    pairs.Add((first, second));
            }
        }
        return pairs;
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
}
