using ArchiViewer.Geometry.Shapes;
using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Simulation;

/// <summary>
/// Tirage d’une forme par ses liens, comme une sphère molle : chaque lien plus long que l’écart visé
/// (<see cref="PhysicsLayoutOptions.PullTargetGap"/>) est un ressort qui la rapproche de sa voisine en proportion de
/// son excès, la force totale étant bornée (<see cref="PhysicsLayoutOptions.PullForce"/>) ; la forme glisse, pas à pas,
/// vers l’équilibre de ses ressorts (une forme reliée à une seule autre va jusqu’à l’écart visé).
/// <list type="bullet">
/// <item>Une forme qu’elle touche (à moins de <see cref="PhysicsLayoutOptions.PullContactGap"/>, ou de leur écart de
/// départ s’il est plus petit) est poussée, et peut à son tour en pousser d’autres, jusqu’à la profondeur
/// <see cref="PhysicsLayoutOptions.PullPushDepth"/> (illimitée par défaut) ; au-delà, une forme est un mur.</item>
/// <item>Pour chaque lien qui tire, le couloir que la forme va traverser, et le lien au-delà, sont balayés : les formes
/// qui s’y trouvent s’écartent sur le côté avant qu’elle arrive.</item>
/// <item>Une forme poussée est retenue par un ancrage faible vers sa place au début du tirage
/// (<see cref="PhysicsLayoutOptions.PullAnchorStiffness"/>).</item>
/// <item>Les voisines et toutes les formes jamais touchées restent fixes : le reste du diagramme ne bouge pas.</item>
/// </list>
/// Chaque pas déplace une forme de sa force multipliée par <see cref="PhysicsLayoutOptions.PullMobility"/>, et d’au
/// plus <see cref="PhysicsLayoutOptions.PullStep"/> pixels. Aucun hasard, ordre
/// de parcours fixe : le tirage est déterministe. Les satellites suivent leur porteur.
/// </summary>
internal sealed class PullSimulation
{
    /// <summary>Profondeur d’une forme jamais touchée.</summary>
    private const int Inactive = -1;

    private readonly LayoutModel _model;
    private readonly PhysicsLayoutOptions _options;
    private readonly int _pulled;
    private readonly IReadOnlyList<int> _neighbors;
    private readonly int[] _depth;
    private readonly double[] _startX;
    private readonly double[] _startY;
    private readonly double[] _startGap;
    private readonly double[] _forceX;
    private readonly double[] _forceY;

    /// <summary>Tire <paramref name="pulled"/> vers ses <paramref name="neighbors"/> (corps mobiles, qui restent fixes).</summary>
    public PullSimulation(LayoutModel model, PhysicsLayoutOptions options, int pulled, IReadOnlyList<int> neighbors)
    {
        _model = model;
        _options = options;
        _pulled = pulled;
        _neighbors = neighbors;
        _depth = Enumerable.Repeat(Inactive, model.Count).ToArray();
        _depth[pulled] = 0;
        _startX = (double[])model.CenterX.Clone();
        _startY = (double[])model.CenterY.Clone();
        _forceX = new double[model.Count];
        _forceY = new double[model.Count];

        // Écarts de départ : deux formes déjà plus proches que l’écart de contact ne sont pas écartées davantage.
        _startGap = new double[model.Count * model.Count];
        var rects = Enumerable.Range(0, model.Count).Select(model.GetRect).ToArray();
        for (var first = 0; first < model.Count; first++)
        {
            for (var second = 0; second < model.Count; second++)
                _startGap[first * model.Count + second] = first == second ? 0 : Geometry2D.Gap(rects[first], rects[second]);
        }
    }

    /// <summary>Corps poussés depuis le début du tirage (sans la forme tirée), dans l’ordre des formes.</summary>
    public IEnumerable<int> Pushed => _model.Movers.Where(body => body != _pulled && _depth[body] != Inactive);

    /// <summary>Vrai quand la forme tirée est à l’écart visé de chacune de ses voisines.</summary>
    public bool IsDone => _neighbors.All(neighbor => Excess(neighbor) <= 0.5);

    /// <summary>Longueur du lien vers une voisine au-delà de l’écart visé (0 s’il est assez court).</summary>
    private double Excess(int neighbor) =>
        Math.Max(0, Geometry2D.Gap(_model.GetRect(_pulled), _model.GetRect(neighbor)) - _options.PullTargetGap);

    /// <summary>Un pas : forces, puis déplacement borné des corps actifs. Renvoie le plus grand déplacement.</summary>
    public double Step()
    {
        Array.Clear(_forceX);
        Array.Clear(_forceY);
        AddPull();
        AddContacts();
        foreach (var neighbor in _neighbors)
            AddSweep(neighbor);
        AddAnchors();
        return Move();
    }

    /// <summary>
    /// Ressorts de la forme tirée : chaque lien trop long tire vers sa voisine en proportion de son excès (le plus long
    /// l’emporte), et la force totale est bornée par <see cref="PhysicsLayoutOptions.PullForce"/>. Près du but, la
    /// force ne fait parcourir que l’excédent : pas de dépassement.
    /// </summary>
    private void AddPull()
    {
        var (forceX, forceY) = (0.0, 0.0);
        foreach (var neighbor in _neighbors)
        {
            var excess = Excess(neighbor);
            if (excess <= 0)
                continue;
            var (x, y) = Direction(_pulled, neighbor);
            forceX += x * excess / _options.PullMobility;
            forceY += y * excess / _options.PullMobility;
        }
        var length = Math.Sqrt(forceX * forceX + forceY * forceY);
        var scale = length > _options.PullForce ? _options.PullForce / length : 1;
        _forceX[_pulled] += forceX * scale;
        _forceY[_pulled] += forceY * scale;
    }

    /// <summary>Contact entre une forme active et toute autre forme ; une forme touchée devient active si possible.</summary>
    private void AddContacts()
    {
        var count = _model.Count;
        for (var first = 0; first < count; first++)
        {
            var firstOwner = _model.Owner[first];
            if (_depth[firstOwner] == Inactive)
                continue;
            for (var second = 0; second < count; second++)
            {
                var secondOwner = _model.Owner[second];
                if (secondOwner == firstOwner || (_depth[secondOwner] != Inactive && second < first))
                    continue;
                var limit = Math.Min(_options.PullContactGap, Math.Max(0, _startGap[first * count + second]));
                var gap = Geometry2D.Gap(_model.GetRect(first), _model.GetRect(second));
                if (gap >= limit)
                    continue;
                Activate(secondOwner, _depth[firstOwner] + 1);
                var (x, y) = Direction(first, second);
                var force = _options.ContactStiffness * (limit - gap);
                Push(secondOwner, x * force, y * force);
                Push(firstOwner, -x * force, -y * force);
            }
        }
    }

    /// <summary>
    /// Balayage le long d’un lien qui tire : le couloir que la forme tirée va traverser jusqu’à son arrêt (sa largeur, plus l’écart de contact) est
    /// dégagé à l’avance, et au-delà le lien seul (marge des liens). Une forme qui s’y trouve est écartée sur le côté où
    /// elle est déjà, perpendiculairement au lien : la forme tirée passe sans la pousser vers sa voisine.
    /// </summary>
    private void AddSweep(int neighbor)
    {
        if (Excess(neighbor) <= 0)
            return;
        var fromX = _model.CenterX[_pulled];
        var fromY = _model.CenterY[_pulled];
        var dx = _model.CenterX[neighbor] - fromX;
        var dy = _model.CenterY[neighbor] - fromY;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 1e-6)
            return;
        var (unitX, unitY) = (dx / length, dy / length);
        var (normalX, normalY) = (-unitY, unitX);
        var leafWidth = HalfExtent(_pulled, normalX, normalY) + _options.PullContactGap;
        var travel = Math.Min(
            length - HalfExtent(neighbor, unitX, unitY) - _options.PullTargetGap,
            HalfExtent(_pulled, unitX, unitY) + _options.PullSweepReach);
        for (var shape = 0; shape < _model.Count; shape++)
        {
            var owner = _model.Owner[shape];
            if (owner == _pulled || owner == neighbor)
                continue;
            var along = (_model.CenterX[shape] - fromX) * unitX + (_model.CenterY[shape] - fromY) * unitY;
            if (along <= 0 || along >= length)
                continue;
            var inCorridor = along - HalfExtent(shape, unitX, unitY) < travel;
            var distance = (_model.CenterX[shape] - fromX) * normalX + (_model.CenterY[shape] - fromY) * normalY;
            var shortfall = HalfExtent(shape, normalX, normalY) + (inCorridor ? leafWidth : _options.EdgeShapeClearance) - Math.Abs(distance);
            if (shortfall <= 0)
                continue;
            Activate(owner, 1);
            var side = distance >= 0 ? 1 : -1;
            var force = _options.ContactStiffness * shortfall;
            Push(owner, side * normalX * force, side * normalY * force);

            // Hors du couloir, le lien contourne l’obstacle : la forme tirée reçoit la moitié de la réaction.
            if (!inCorridor)
                Push(_pulled, -side * normalX * force / 2, -side * normalY * force / 2);
        }
    }

    /// <summary>Demi-épaisseur d’une forme le long d’une direction unitaire.</summary>
    private double HalfExtent(int shape, double x, double y) =>
        Math.Abs(x) * _model.Width[shape] / 2 + Math.Abs(y) * _model.Height[shape] / 2;

    /// <summary>Ancrage faible des corps poussés vers leur place au début du tirage.</summary>
    private void AddAnchors()
    {
        foreach (var body in Pushed)
        {
            _forceX[body] += _options.PullAnchorStiffness * (_startX[body] - _model.CenterX[body]);
            _forceY[body] += _options.PullAnchorStiffness * (_startY[body] - _model.CenterY[body]);
        }
    }

    /// <summary>Déplace chaque corps actif d’au plus un pas ; renvoie le plus grand déplacement.</summary>
    private double Move()
    {
        var largest = 0.0;
        foreach (var body in _model.Movers)
        {
            if (_depth[body] == Inactive)
                continue;
            var length = Math.Sqrt(_forceX[body] * _forceX[body] + _forceY[body] * _forceY[body]);
            if (length < 1e-9)
                continue;
            var scale = Math.Min(_options.PullMobility, _options.PullStep / length);
            _model.MoveBody(body, _forceX[body] * scale, _forceY[body] * scale);
            largest = Math.Max(largest, length * scale);
        }
        _model.SyncSatellites();
        return largest;
    }

    /// <summary>Rend un corps actif s’il ne l’est pas, que la profondeur le permet, et que ce n’est pas une voisine.</summary>
    private void Activate(int body, int depth)
    {
        if (_depth[body] == Inactive && !_neighbors.Contains(body) && depth <= _options.PullPushDepth)
            _depth[body] = depth;
    }

    /// <summary>Force sur un corps actif (un corps inactif est un mur : la force est perdue).</summary>
    private void Push(int body, double forceX, double forceY)
    {
        if (_depth[body] == Inactive)
            return;
        _forceX[body] += forceX;
        _forceY[body] += forceY;
    }

    private (double X, double Y) Direction(int first, int second)
    {
        var dx = _model.CenterX[second] - _model.CenterX[first];
        var dy = _model.CenterY[second] - _model.CenterY[first];
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length > 1e-6)
            return (dx / length, dy / length);
        var angle = (first * 7 + second * 13) % 16 * Math.PI / 8;
        return (Math.Cos(angle), Math.Sin(angle));
    }
}
