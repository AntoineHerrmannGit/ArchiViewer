using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Simulation;

/// <summary>
/// Relaxation physique : à chaque itération, on calcule la force totale subie par chaque corps,
/// puis on le déplace dans la direction de cette force, d’une distance limitée par la « température ».
/// La température baisse d’une itération à l’autre : au début les formes bougent beaucoup (le « gaz » est chaud),
/// à la fin elles se figent dans un équilibre.
/// <para>Forces (une force positive entre deux corps les éloigne, une force négative les rapproche) :</para>
/// <list type="bullet">
/// <item><b>Contact</b> (Van der Waals, cœur répulsif) : deux formes dont l’écart est inférieur à la marge se repoussent fortement.</item>
/// <item><b>Lien</b> : un ressort de longueur de repos ; il attire deux formes reliées trop éloignées et repousse
/// deux formes reliées trop proches. Leur écart tend vers une distance d’équilibre.</item>
/// <item><b>Répulsion faible</b> entre formes non reliées, nulle au-delà d’une portée : l’espace se répartit
/// sans que le diagramme « explose » ni devienne uniforme.</item>
/// <item><b>Groupes</b> (des « molécules ») : chaque membre est attiré vers le centre de son groupe ;
/// deux formes de groupes différents trop proches se repoussent, pour que les groupes restent distincts.</item>
/// <item><b>Familles</b> de la matrice d’adjacence : attraction faible vers le centre de la famille.</item>
/// <item><b>Ancrage</b> : ressort faible vers la position de départ (plus faible encore pour un texte libre).</item>
/// <item><b>Dégagement des liens</b> : une forme trop proche d’un lien qui ne la concerne pas en est repoussée,
/// et les extrémités du lien sont poussées dans l’autre sens.</item>
/// <item><b>Dégagement des libellés</b> : de même, une forme trop proche du libellé d’un lien en est repoussée,
/// et les extrémités du lien (qui emportent le libellé) sont poussées dans l’autre sens.</item>
/// </list>
/// Les forces subies par un satellite (texte collé à une forme) sont transmises à sa forme porteuse ;
/// deux formes qui se déplacent ensemble n’exercent aucune force l’une sur l’autre.
/// Le calcul est déterministe : aucun hasard, ordre de parcours fixe.
/// </summary>
internal sealed class ForceSimulation(LayoutModel model, PhysicsLayoutOptions options, Func<LinkRoutes>? routes = null)
{
    private readonly double[] _forceX = new double[model.Count];
    private readonly double[] _forceY = new double[model.Count];
    private LinkRoutes? _routes;

    /// <summary>Fournisseur du vrai tracé des liens et de leurs libellés (null dans certains tests).</summary>
    public Func<LinkRoutes>? Routes => routes;
    private int _iterationsSinceRoutes;

    /// <summary>
    /// Oublie les tracés gardés : la prochaine itération les recalcule. À appeler quand la disposition a changé sans
    /// la simulation (essai repris d’un instantané), pour que les forces ne viennent pas des tracés d’une autre
    /// disposition.
    /// </summary>
    public void ForgetRoutes()
    {
        _routes = null;
        _iterationsSinceRoutes = 0;
    }

    /// <summary>
    /// Exécute <paramref name="iterations"/> itérations, la température baissant linéairement ;
    /// <paramref name="stepped"/>, facultatif, est appelé après chacune avec son rang.
    /// </summary>
    public void Run(
        int iterations, double startTemperature, double endTemperature, CancellationToken cancellationToken,
        Action<int>? stepped = null)
    {
        for (var iteration = 0; iteration < iterations; iteration++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var progress = iterations <= 1 ? 1 : (double)iteration / (iterations - 1);
            Step(startTemperature + (endTemperature - startTemperature) * progress);
            stepped?.Invoke(iteration);
        }
    }

    /// <summary>Une itération : forces, puis déplacement borné par la température.</summary>
    public void Step(double temperature)
    {
        Array.Clear(_forceX);
        Array.Clear(_forceY);
        AddPairForces();
        AddCentroidForces(model.GroupIndex, model.GroupCount, options.GroupStiffness, useNaturalRadius: false);
        AddCentroidForces(model.BlockIndex, model.BlockIndex.Length == 0 ? 0 : model.BlockIndex.Max() + 1, options.BlockStiffness, useNaturalRadius: true);
        AddAnchorForces();
        AddEdgeClearanceForces();
        AddLabelClearanceForces();
        Move(temperature);
    }

    /// <summary>Contact, ressorts des liens, répulsion faible et séparation des groupes, pour chaque paire de formes.</summary>
    private void AddPairForces()
    {
        var count = model.Count;
        for (var first = 0; first < count; first++)
        {
            for (var second = first + 1; second < count; second++)
            {
                if (model.MoveTogether(first, second))
                    continue;

                var (directionX, directionY) = Direction(first, second);
                var gap = Geometry2D.Gap(model.GetRect(first), model.GetRect(second));
                var force = 0.0;

                // Cœur répulsif : très fort sous la marge, d’autant plus que les formes se chevauchent.
                if (gap < options.Margin)
                    force += options.ContactStiffness * (options.Margin - gap);

                if (model.AreLinked(first, second))
                {
                    // Ressort : > 0 (repousse) si l’écart est sous la longueur de repos, < 0 (attire) au-delà.
                    force += options.LinkStiffness * (options.LinkRestLength - gap);
                }
                else if (gap < options.RepulsionRange)
                {
                    // Répulsion faible qui s’annule à la portée : pas d’action à distance illimitée.
                    force += options.RepulsionStrength * (1 - Math.Max(0, gap) / options.RepulsionRange);
                }

                var firstGroup = model.GroupIndex[first];
                var secondGroup = model.GroupIndex[second];
                if (firstGroup >= 0 && secondGroup >= 0 && firstGroup != secondGroup && gap < options.GroupSeparation)
                    force += options.GroupSeparationStiffness * (options.GroupSeparation - gap);

                Push(second, directionX * force, directionY * force);
                Push(first, -directionX * force, -directionY * force);
            }
        }
    }

    /// <summary>
    /// Attraction de chaque membre vers le centre de son ensemble. Pour un groupe, l’attraction agit toujours
    /// (une molécule reste soudée) ; pour une famille, seulement au-delà de son rayon naturel.
    /// </summary>
    private void AddCentroidForces(int[] membership, int setCount, double stiffness, bool useNaturalRadius)
    {
        if (setCount == 0 || stiffness <= 0)
            return;

        var sumX = new double[setCount];
        var sumY = new double[setCount];
        var members = new int[setCount];
        for (var index = 0; index < model.Count; index++)
        {
            var set = membership[index];
            if (set < 0)
                continue;
            sumX[set] += model.CenterX[index];
            sumY[set] += model.CenterY[index];
            members[set]++;
        }

        for (var index = 0; index < model.Count; index++)
        {
            var set = membership[index];
            if (set < 0 || members[set] < 2)
                continue;
            var dx = sumX[set] / members[set] - model.CenterX[index];
            var dy = sumY[set] / members[set] - model.CenterY[index];
            if (useNaturalRadius)
            {
                var distance = Math.Sqrt(dx * dx + dy * dy);
                var radius = Evaluation.LayoutEvaluator.NaturalRadius(members[set], options);
                if (distance <= radius)
                    continue;
                var excess = (distance - radius) / distance;
                dx *= excess;
                dy *= excess;
            }
            Push(index, stiffness * dx, stiffness * dy);
        }
    }

    private void AddAnchorForces()
    {
        foreach (var body in model.Movers)
        {
            var stiffness = options.AnchorStiffness * (model.IsFreeText[body] ? options.FreeTextAnchorFactor : 1);
            _forceX[body] += stiffness * (model.AnchorX[body] - model.CenterX[body]);
            _forceY[body] += stiffness * (model.AnchorY[body] - model.CenterY[body]);
        }
    }

    /// <summary>
    /// Dégagement des liens. Le vrai tracé des liens (droit, spline ou Manhattan) est recalculé toutes les
    /// <see cref="PhysicsLayoutOptions.RouteRefreshInterval"/> itérations : entre deux calculs, les formes ne bougent
    /// que de quelques pixels, et le calcul exact à chaque itération coûterait cher. Sans fournisseur de tracés
    /// (tests), chaque lien est approché par des segments de centre à centre.
    /// Une forme trop proche d’un segment est repoussée selon la normale du segment ; les extrémités du lien
    /// reçoivent la réaction opposée, partagée entre elles.
    /// </summary>
    private void AddEdgeClearanceForces()
    {
        if (routes is not null && (_routes is null || ++_iterationsSinceRoutes >= options.RouteRefreshInterval))
        {
            _routes = routes();
            _iterationsSinceRoutes = 0;
        }

        for (var index = 0; index < model.Links.Count; index++)
        {
            var link = model.Links[index];
            var ends = link.Ends.ToArray();
            var endOwners = ends.Select(end => model.Owner[end]).ToHashSet();
            if (endOwners.Count < 2)
                continue;

            foreach (var (from, to) in Segments(index, link))
            {
                for (var body = 0; body < model.Count; body++)
                {
                    if (endOwners.Contains(model.Owner[body]))
                        continue;
                    ApplyClearance(body, from, to, ends);
                }
            }
        }
    }

    private IEnumerable<(Point2D From, Point2D To)> Segments(int index, LayoutLink link)
    {
        if (_routes is not null)
        {
            var polyline = _routes.Polylines[index];
            for (var point = 1; point < polyline.Count; point++)
                yield return (polyline[point - 1], polyline[point]);
            yield break;
        }

        yield return (
            new Point2D(model.CenterX[link.Source], model.CenterY[link.Source]),
            new Point2D(model.CenterX[link.Target], model.CenterY[link.Target]));
    }

    private void ApplyClearance(int body, Point2D from, Point2D to, int[] ends)
    {
        var clearance = options.Margin / 2;
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 1e-6)
            return;

        var px = model.CenterX[body] - from.X;
        var py = model.CenterY[body] - from.Y;
        var along = (px * dx + py * dy) / (length * length);
        if (along is <= 0 or >= 1)
            return;

        // Distance signée du centre au segment, moins la demi-épaisseur de la forme vue depuis la normale.
        var normalX = -dy / length;
        var normalY = dx / length;
        var signedDistance = px * normalX + py * normalY;
        var halfExtent = Math.Abs(normalX) * model.Width[body] / 2 + Math.Abs(normalY) * model.Height[body] / 2;
        var free = Math.Abs(signedDistance) - halfExtent;
        if (free >= clearance)
            return;

        var side = signedDistance >= 0 ? 1 : -1;
        var force = options.EdgeClearanceStiffness * (clearance - free);
        Push(body, side * normalX * force, side * normalY * force);
        var share = force / ends.Length;
        foreach (var end in ends)
            Push(end, -side * normalX * share, -side * normalY * share);
    }

    /// <summary>
    /// Dégagement des libellés (seulement avec le vrai tracé, qui seul donne leur position) : une forme à moins d’une
    /// demi-marge du cadre d’un libellé est repoussée depuis le centre du libellé ; les extrémités du lien reçoivent
    /// la réaction. Si la forme est une extrémité, la réaction va à l’autre : le lien s’allonge et le libellé, placé
    /// vers son milieu, s’éloigne des deux.
    /// </summary>
    private void AddLabelClearanceForces()
    {
        if (_routes is null)
            return;

        var clearance = options.Margin / 2;
        for (var index = 0; index < model.Links.Count; index++)
        {
            var link = model.Links[index];
            if (_routes.Labels[index] is not { } label || model.MoveTogether(link.Source, link.Target))
                continue;

            for (var body = 0; body < model.Count; body++)
            {
                var gap = Geometry2D.Gap(label, model.GetRect(body));
                if (gap >= clearance)
                    continue;

                var dx = model.CenterX[body] - label.Center.X;
                var dy = model.CenterY[body] - label.Center.Y;
                var length = Math.Sqrt(dx * dx + dy * dy);
                if (length < 1e-6)
                {
                    // Centres confondus : on s’écarte dans le sens du lien.
                    dx = model.CenterX[link.Target] - model.CenterX[link.Source];
                    dy = model.CenterY[link.Target] - model.CenterY[link.Source];
                    length = Math.Sqrt(dx * dx + dy * dy);
                    if (length < 1e-6)
                        continue;
                }
                var force = options.EdgeClearanceStiffness * (clearance - gap);
                var (forceX, forceY) = (dx / length * force, dy / length * force);

                Push(body, forceX, forceY);
                var others = link.Ends.Where(end => !model.MoveTogether(end, body)).ToArray();
                foreach (var end in others)
                    Push(end, -forceX / others.Length, -forceY / others.Length);
            }
        }
    }

    /// <summary>Déplace chaque corps mobile, au plus de <paramref name="temperature"/> pixels, puis recolle les satellites.</summary>
    private void Move(double temperature)
    {
        foreach (var body in model.Movers)
        {
            var forceX = _forceX[body];
            var forceY = _forceY[body];
            var length = Math.Sqrt(forceX * forceX + forceY * forceY);
            if (length < 1e-9)
                continue;
            var scale = Math.Min(1, temperature / length);
            model.CenterX[body] += forceX * scale;
            model.CenterY[body] += forceY * scale;
        }
        model.SyncSatellites();
    }

    /// <summary>Ajoute une force à une forme ; celle d’un satellite revient à sa forme porteuse.</summary>
    private void Push(int body, double forceX, double forceY)
    {
        var owner = model.Owner[body];
        _forceX[owner] += forceX;
        _forceY[owner] += forceY;
    }

    /// <summary>
    /// Direction unitaire de la première forme vers la seconde. Si leurs centres coïncident,
    /// une direction fixe, déduite des indices, les sépare (toujours la même : calcul déterministe).
    /// </summary>
    private (double X, double Y) Direction(int first, int second)
    {
        var dx = model.CenterX[second] - model.CenterX[first];
        var dy = model.CenterY[second] - model.CenterY[first];
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length > 1e-6)
            return (dx / length, dy / length);
        var angle = (first * 7 + second * 13) % 16 * Math.PI / 8;
        return (Math.Cos(angle), Math.Sin(angle));
    }
}
