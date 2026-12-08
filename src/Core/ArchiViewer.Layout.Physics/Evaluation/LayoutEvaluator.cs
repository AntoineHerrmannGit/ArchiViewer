using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Evaluation;

/// <summary>
/// Note d’une disposition. Deux fautes sont éliminées en priorité (comparaison dans cet ordre) :
/// les chevauchements de formes, puis les liens qui passent sous une forme. À égalité, c’est le coût pondéré
/// qui départage : croisements, espacement, groupes, familles et éloignement de la position de départ.
/// </summary>
internal readonly record struct LayoutScore(
    int Overlaps,
    int EdgesThroughShapes,
    int Crossings,
    double Weighted) : IComparable<LayoutScore>
{
    /// <summary>Écart de coût pondéré en dessous duquel deux dispositions sont jugées équivalentes.</summary>
    public const double Tolerance = 1e-6;

    public int CompareTo(LayoutScore other)
    {
        if (Overlaps != other.Overlaps)
            return Overlaps.CompareTo(other.Overlaps);
        if (EdgesThroughShapes != other.EdgesThroughShapes)
            return EdgesThroughShapes.CompareTo(other.EdgesThroughShapes);
        if (Math.Abs(Weighted - other.Weighted) <= Tolerance)
            return 0;
        return Weighted.CompareTo(other.Weighted);
    }

    public bool IsBetterThan(LayoutScore other) => CompareTo(other) < 0;
}

/// <summary>
/// Évaluation exacte d’une disposition, avec le vrai tracé des liens (<see cref="IEdgeShapeBuilder"/>, comme à l’écran),
/// leurs réglages manuels étant effacés comme ils le seront après l’optimisation.
/// </summary>
internal sealed class LayoutEvaluator(LayoutModel model, IEdgeShapeBuilder edgeShapes, PhysicsLayoutOptions options)
{
    /// <summary>Points calculés le long d’une courbe de Bézier pour la remplacer par une ligne brisée.</summary>
    public const int CurveSamples = 12;

    /// <summary>Réduction des formes (pixels) pour ne pas compter un lien qui frôle un bord.</summary>
    public const double ShapeInset = 2;

    /// <summary>Rayon (pixels) autour d’une forme commune à deux liens où leurs croisements ne comptent pas.</summary>
    public const double SharedEndTolerance = 4;

    public LayoutScore Evaluate() => Evaluate(out _);

    /// <summary>Évalue la disposition et renvoie les paires de liens qui se croisent (indices dans <see cref="LayoutModel.Links"/>).</summary>
    public LayoutScore Evaluate(out IReadOnlyList<(int First, int Second)> crossingPairs)
    {
        var rects = Enumerable.Range(0, model.Count).Select(model.GetRect).ToArray();
        var polylines = BuildPolylines();

        var (overlaps, spacingShortfall) = MeasureSpacing(rects);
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

    /// <summary>Tracé exact de chaque lien, sous forme de lignes brisées (une par figure : tronc et branches).</summary>
    public List<Point2D>[][] BuildPolylines()
    {
        var result = new List<Point2D>[model.Links.Count][];
        for (var index = 0; index < model.Links.Count; index++)
        {
            var link = model.Links[index];
            var source = model.PlacedNode(link.Source);
            var targets = link.Targets.Select(model.PlacedNode).ToArray();
            EdgeShape shape;
            try
            {
                shape = edgeShapes.Build(link.Edge, source, targets);
            }
            catch (ArgumentException)
            {
                result[index] = [];
                continue;
            }
            result[index] = shape.Figures.Select(Flatten).ToArray();
        }
        return result;
    }

    private static List<Point2D> Flatten(PathFigure2D figure)
    {
        var points = new List<Point2D> { figure.Start };
        var current = figure.Start;
        foreach (var segment in figure.Segments)
        {
            switch (segment)
            {
                case CubicBezierSegment2D cubic:
                    for (var sample = 1; sample <= CurveSamples; sample++)
                    {
                        var (position, _) = BezierMath.GetCubicPointAndTangent(
                            current, cubic.Control1, cubic.Control2, cubic.End, (double)sample / CurveSamples);
                        points.Add(position);
                    }
                    break;
                case QuadraticBezierSegment2D quadratic:
                    for (var sample = 1; sample <= CurveSamples; sample++)
                    {
                        var t = (double)sample / CurveSamples;
                        var inverse = 1 - t;
                        points.Add(new Point2D(
                            inverse * inverse * current.X + 2 * inverse * t * quadratic.Control.X + t * t * quadratic.End.X,
                            inverse * inverse * current.Y + 2 * inverse * t * quadratic.Control.Y + t * t * quadratic.End.Y));
                    }
                    break;
                default:
                    points.Add(segment.End);
                    break;
            }
            current = segment.End;
        }
        return points;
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
    private int CountEdgesThroughShapes(Rect2D[] rects, List<Point2D>[][] polylines) =>
        FindEdgesThroughShapes(rects, polylines).Count;

    /// <summary>Liens qui passent sous une forme : (indice du lien, forme traversée, segment en cause).</summary>
    public List<(int Link, int Body, Point2D From, Point2D To)> FindEdgesThroughShapes()
    {
        var rects = Enumerable.Range(0, model.Count).Select(model.GetRect).ToArray();
        return FindEdgesThroughShapes(rects, BuildPolylines());
    }

    private List<(int Link, int Body, Point2D From, Point2D To)> FindEdgesThroughShapes(Rect2D[] rects, List<Point2D>[][] polylines)
    {
        var found = new List<(int, int, Point2D, Point2D)>();
        for (var index = 0; index < model.Links.Count; index++)
        {
            var link = model.Links[index];
            var figures = polylines[index];
            if (Bounds(figures) is not { } linkBounds)
                continue;

            for (var body = 0; body < model.Count; body++)
            {
                if (!linkBounds.IntersectsWith(rects[body]))
                    continue;
                for (var figure = 0; figure < figures.Length; figure++)
                {
                    if (ExcludedOwners(link, figure, figures.Length).Contains(model.Owner[body]))
                        continue;
                    if (FirstEnteringSegment(figures[figure], rects[body], model.Nodes[body].Shape) is not { } segment)
                        continue;
                    found.Add((index, body, segment.From, segment.To));
                    break;
                }
            }
        }
        return found;
    }

    /// <summary>
    /// Formes qu’une figure du lien a le droit de traverser : ses propres extrémités (et les textes collés à elles).
    /// Un lien multi-cibles est dessiné comme un tronc partant de la source puis une branche par cible :
    /// le tronc ne touche que la source, et chaque branche ne touche que la source et sa propre cible.
    /// Une branche qui passe sous une autre cible du même lien est donc bien comptée.
    /// </summary>
    private HashSet<int> ExcludedOwners(LayoutLink link, int figure, int figureCount)
    {
        if (link.Targets.Length < 2 || figureCount != link.Targets.Length + 1)
            return link.Ends.Select(end => model.Owner[end]).ToHashSet();
        return figure == 0
            ? [model.Owner[link.Source]]
            : [model.Owner[link.Source], model.Owner[link.Targets[figure - 1]]];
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
    /// Paires de liens qui se croisent (comptées une fois par paire). Un croisement situé sur une forme commune
    /// aux deux liens ne compte pas : deux liens qui partent de la même forme se rejoignent naturellement.
    /// </summary>
    private List<(int First, int Second)> FindCrossings(Rect2D[] rects, List<Point2D>[][] polylines)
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

    private static bool Cross(List<Point2D>[] first, List<Point2D>[] second, Rect2D[] sharedEnds)
    {
        foreach (var a in first)
        {
            foreach (var b in second)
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

    private static Rect2D? Bounds(List<Point2D>[] polylines)
    {
        Rect2D? bounds = null;
        foreach (var point in polylines.SelectMany(polyline => polyline))
            bounds = bounds is { } current ? current.Union(point) : new Rect2D(point.X, point.Y, 0, 0);
        return bounds;
    }
}
