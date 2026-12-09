using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Places lointaines où essayer une forme : le point d’équilibre de ses voisins, et les huit places autour de
/// chacun d’eux (à une longueur de lien). Une estimation rapide, avec des liens droits de centre à centre,
/// classe ces places : seules les plus prometteuses sont jugées avec le vrai tracé des liens, qui coûte cher.
/// </summary>
internal sealed class RelocationCandidates(LayoutModel model, PhysicsLayoutOptions options)
{
    /// <summary>Places proposées pour un corps mobile, dans un ordre fixe (vide s’il n’a pas de voisin).</summary>
    public List<Point2D> Around(int body)
    {
        var neighbors = model.MoverNeighbors(body);
        var places = new List<Point2D>();
        if (neighbors.Count == 0)
            return places;

        places.Add(Barycenter(neighbors));
        foreach (var neighbor in neighbors)
        {
            var reachX = (model.Width[neighbor] + model.Width[body]) / 2 + options.LinkRestLength;
            var reachY = (model.Height[neighbor] + model.Height[body]) / 2 + options.LinkRestLength;
            for (var sx = -1; sx <= 1; sx++)
            {
                for (var sy = -1; sy <= 1; sy++)
                {
                    if (sx != 0 || sy != 0)
                        places.Add(new Point2D(model.CenterX[neighbor] + sx * reachX, model.CenterY[neighbor] + sy * reachY));
                }
            }
        }
        return places;
    }

    /// <summary>Point d’équilibre (moyenne des centres) des corps donnés.</summary>
    public Point2D Barycenter(IReadOnlyList<int> bodies) =>
        new(bodies.Average(body => model.CenterX[body]), bodies.Average(body => model.CenterY[body]));

    /// <summary>Les places les plus prometteuses pour un corps, d’après l’estimation rapide (à égalité, l’ordre de <see cref="Around"/>).</summary>
    public IReadOnlyList<Point2D> Best(int body, int count) =>
        Around(body)
            .Select((place, order) => (Place: place, Order: order, Cost: Estimate(body, place)))
            .OrderBy(candidate => candidate.Cost)
            .ThenBy(candidate => candidate.Order)
            .Take(count)
            .Select(candidate => candidate.Place)
            .ToArray();

    /// <summary>
    /// Coût estimé du corps placé en <paramref name="place"/>, les autres restant fixes. Les liens sont des segments
    /// de centre à centre ; on compte leurs croisements, les formes qu’ils traversent, les formes que le corps
    /// recouvre, et on ajoute la longueur des liens du corps et son éloignement de la position de départ.
    /// </summary>
    public double Estimate(int body, Point2D place)
    {
        var dx = place.X - model.CenterX[body];
        var dy = place.Y - model.CenterY[body];
        Point2D Center(int index) => model.Owner[index] == body
            ? new Point2D(model.CenterX[index] + dx, model.CenterY[index] + dy)
            : new Point2D(model.CenterX[index], model.CenterY[index]);
        Rect2D Rect(int index) => model.Owner[index] == body
            ? new Rect2D(model.CenterX[index] + dx - model.Width[index] / 2, model.CenterY[index] + dy - model.Height[index] / 2, model.Width[index], model.Height[index])
            : model.GetRect(index);
        bool Moves(LayoutLink link) => model.Owner[link.Source] == body || model.Owner[link.Target] == body;

        var crossings = 0;
        var throughShapes = 0;
        var length = 0.0;
        foreach (var link in model.Links)
        {
            if (!Moves(link) || link.Source == link.Target)
                continue;
            var from = Center(link.Source);
            var to = Center(link.Target);
            length += Math.Sqrt((to.X - from.X) * (to.X - from.X) + (to.Y - from.Y) * (to.Y - from.Y));

            foreach (var other in model.Links)
            {
                if (Moves(other) || other.Source == other.Target || other.Ends.Intersect(link.Ends).Any())
                    continue;
                if (Geometry2D.SegmentsCross(from, to, Center(other.Source), Center(other.Target), out _))
                    crossings++;
            }
            for (var index = 0; index < model.Count; index++)
            {
                var owner = model.Owner[index];
                if (owner == model.Owner[link.Source] || owner == model.Owner[link.Target])
                    continue;
                if (Geometry2D.SegmentEntersShape(from, to, Rect(index), model.Nodes[index].Shape, LayoutEvaluator.ShapeInset))
                    throughShapes++;
            }
        }

        // Liens des autres qui passeraient sous le corps déplacé, et formes qu’il recouvrirait.
        var overlaps = 0;
        for (var index = 0; index < model.Count; index++)
        {
            if (model.Owner[index] != body)
                continue;
            var rect = Rect(index);
            foreach (var link in model.Links)
            {
                if (Moves(link) || link.Source == link.Target)
                    continue;
                if (Geometry2D.SegmentEntersShape(Center(link.Source), Center(link.Target), rect, model.Nodes[index].Shape, LayoutEvaluator.ShapeInset))
                    throughShapes++;
            }
            for (var other = 0; other < model.Count; other++)
            {
                if (model.Owner[other] != body && Geometry2D.Gap(rect, model.GetRect(other)) < options.MinimumGap)
                    overlaps++;
            }
        }

        var displacement = Math.Sqrt((place.X - model.InitialX[body]) * (place.X - model.InitialX[body]) +
                                     (place.Y - model.InitialY[body]) * (place.Y - model.InitialY[body]));
        return crossings * options.CrossingWeight +
               (throughShapes + overlaps) * options.AnnealingFaultCost +
               length * options.DisplacementWeight +
               displacement * options.DisplacementWeight;
    }
}
