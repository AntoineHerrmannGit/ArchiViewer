using ArchiViewer.Layout.Physics.Clustering;
using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Starts;

/// <summary>Disposition de départ d’une recherche.</summary>
internal enum StartKind
{
    /// <summary>La disposition de l’utilisateur.</summary>
    Current,

    /// <summary>Par couches, de haut en bas, dans le sens des liens.</summary>
    LayeredVertical,

    /// <summary>Par couches, de gauche à droite.</summary>
    LayeredHorizontal,

    /// <summary>En grille, dans l’ordre de la matrice d’adjacence (les familles restent contiguës).</summary>
    FamilyGrid
}

/// <summary>
/// Départs « globaux » : des dispositions calculées à partir des seuls liens, très différentes de celle de
/// l’utilisateur. Les recherches locales ne peuvent pas y arriver depuis la disposition de l’utilisateur ;
/// elles les affinent ensuite comme les autres départs. Seules les formes reliées sont replacées (les satellites
/// suivent leur porteur) ; les formes isolées, souvent des annotations, restent où elles sont.
/// La nouvelle disposition est centrée sur l’ancienne, et les ancrages suivent les formes. L’éloignement reste
/// mesuré depuis la disposition de l’utilisateur : un départ global ne l’emporte que s’il apporte assez.
/// </summary>
internal static class GlobalStarts
{
    /// <summary>Passes de l’ordonnancement par barycentres (alternativement vers le bas et vers le haut).</summary>
    public const int OrderingSweeps = 8;

    public static void Apply(LayoutModel model, PhysicsLayoutOptions options, StartKind kind)
    {
        var positions = kind switch
        {
            StartKind.LayeredVertical => Layered(model, options, vertical: true),
            StartKind.LayeredHorizontal => Layered(model, options, vertical: false),
            StartKind.FamilyGrid => FamilyGrid(model, options),
            _ => null
        };
        if (positions is null || positions.Count == 0)
            return;

        // Même centre que les formes replacées avaient au départ.
        var shiftX = positions.Keys.Average(body => model.CenterX[body]) - positions.Values.Average(position => position.X);
        var shiftY = positions.Keys.Average(body => model.CenterY[body]) - positions.Values.Average(position => position.Y);
        foreach (var (body, (x, y)) in positions)
            model.MoveBodyTo(body, x + shiftX, y + shiftY);
        model.SyncSatellites();
    }

    /// <summary>Corps mobiles reliés à au moins un autre, avec leurs voisins.</summary>
    private static Dictionary<int, IReadOnlyList<int>> LinkedMovers(LayoutModel model) =>
        model.Movers
            .Select(body => (Body: body, Neighbors: model.MoverNeighbors(body)))
            .Where(entry => entry.Neighbors.Count > 0)
            .ToDictionary(entry => entry.Body, entry => entry.Neighbors);

    /// <summary>
    /// Disposition par couches (à la Sugiyama) :
    /// <list type="number">
    /// <item>les cycles sont rompus par un parcours en profondeur (un lien qui remonte est ignoré) ;</item>
    /// <item>chaque forme va dans la couche qui suit la plus éloignée de ses sources (plus long chemin) ;</item>
    /// <item>dans chaque couche, les formes sont d’abord rangées comme chez l’utilisateur, puis par barycentre de
    /// leurs voisins des couches adjacentes, ce qui réduit les croisements.</item>
    /// </list>
    /// </summary>
    internal static Dictionary<int, (double X, double Y)> Layered(LayoutModel model, PhysicsLayoutOptions options, bool vertical)
    {
        var linked = LinkedMovers(model);
        var bodies = linked.Keys.Order().ToArray();
        if (bodies.Length == 0)
            return [];

        // Liens orientés entre corps mobiles (sans doublon), dans l’ordre des liens.
        var successors = bodies.ToDictionary(body => body, _ => new List<int>());
        foreach (var link in model.Links)
        {
            var source = model.Owner[link.Source];
            var target = model.Owner[link.Target];
            if (source != target && successors.ContainsKey(source) && successors.ContainsKey(target) && !successors[source].Contains(target))
                successors[source].Add(target);
        }

        // Parcours en profondeur : ordre topologique (postfixe inversé) sans les liens qui remontent.
        var state = bodies.ToDictionary(body => body, _ => 0); // 0 : non vu, 1 : en cours, 2 : fini
        var postOrder = new List<int>();
        var acyclic = bodies.ToDictionary(body => body, _ => new List<int>());
        foreach (var root in bodies)
        {
            if (state[root] != 0)
                continue;
            var stack = new Stack<(int Body, int Next)>();
            stack.Push((root, 0));
            state[root] = 1;
            while (stack.Count > 0)
            {
                var (body, next) = stack.Pop();
                if (next < successors[body].Count)
                {
                    stack.Push((body, next + 1));
                    var target = successors[body][next];
                    if (state[target] == 1)
                        continue; // lien qui remonte : ignoré
                    acyclic[body].Add(target);
                    if (state[target] == 0)
                    {
                        state[target] = 1;
                        stack.Push((target, 0));
                    }
                }
                else
                {
                    state[body] = 2;
                    postOrder.Add(body);
                }
            }
        }

        var layer = bodies.ToDictionary(body => body, _ => 0);
        for (var index = postOrder.Count - 1; index >= 0; index--)
        {
            var body = postOrder[index];
            foreach (var target in acyclic[body])
                layer[target] = Math.Max(layer[target], layer[body] + 1);
        }

        var layerCount = layer.Values.Max() + 1;
        var layers = Enumerable.Range(0, layerCount)
            .Select(level => bodies.Where(body => layer[body] == level)
                .OrderBy(body => vertical ? model.CenterX[body] : model.CenterY[body])
                .ThenBy(body => body)
                .ToList())
            .ToArray();

        // Rangs dans la couche, affinés par barycentres des voisins des couches adjacentes.
        var rank = new Dictionary<int, double>();
        void Rank(List<int> members)
        {
            for (var position = 0; position < members.Count; position++)
                rank[members[position]] = position;
        }
        foreach (var members in layers)
            Rank(members);
        for (var sweep = 0; sweep < OrderingSweeps; sweep++)
        {
            var down = sweep % 2 == 0;
            for (var step = 1; step < layerCount; step++)
            {
                var level = down ? step : layerCount - 1 - step;
                var adjacent = down ? level - 1 : level + 1;
                var members = layers[level];
                var keys = members.ToDictionary(body => body, body =>
                {
                    var around = linked[body].Where(neighbor => layer[neighbor] == adjacent).ToArray();
                    return around.Length > 0 ? around.Average(neighbor => rank[neighbor]) : rank[body];
                });
                layers[level] = members.OrderBy(body => keys[body]).ThenBy(body => rank[body]).ThenBy(body => body).ToList();
                Rank(layers[level]);
            }
        }

        // Coordonnées : couches espacées d’une longueur de lien ; formes centrées dans leur couche.
        var positions = new Dictionary<int, (double X, double Y)>();
        var along = 0.0;
        foreach (var members in layers)
        {
            var thickness = members.Max(body => vertical ? model.Height[body] : model.Width[body]);
            var sizes = members.Select(body => vertical ? model.Width[body] : model.Height[body]).ToArray();
            var gap = options.Margin * 1.5;
            var across = -(sizes.Sum() + gap * (sizes.Length - 1)) / 2;
            for (var position = 0; position < members.Count; position++)
            {
                var center = across + sizes[position] / 2;
                positions[members[position]] = vertical ? (center, along + thickness / 2) : (along + thickness / 2, center);
                across += sizes[position] + gap;
            }
            along += thickness + options.LinkRestLength;
        }
        return positions;
    }

    /// <summary>
    /// Grille presque carrée parcourue en serpentin (une ligne sur deux de droite à gauche), dans l’ordre de la
    /// matrice d’adjacence : deux formes consécutives, souvent reliées, restent voisines.
    /// </summary>
    internal static Dictionary<int, (double X, double Y)> FamilyGrid(LayoutModel model, PhysicsLayoutOptions options)
    {
        var linked = LinkedMovers(model);
        var order = AdjacencyOrdering.Order(model.Neighbors)
            .Select(index => model.Owner[index])
            .Distinct()
            .Where(linked.ContainsKey)
            .ToArray();
        var positions = new Dictionary<int, (double X, double Y)>();
        if (order.Length == 0)
            return positions;

        var columns = (int)Math.Ceiling(Math.Sqrt(order.Length));
        var cellWidth = order.Max(body => model.Width[body]) + options.LinkRestLength * 0.75;
        var cellHeight = order.Max(body => model.Height[body]) + options.LinkRestLength * 0.75;
        for (var position = 0; position < order.Length; position++)
        {
            var row = position / columns;
            var column = position % columns;
            if (row % 2 == 1)
                column = columns - 1 - column;
            positions[order[position]] = (column * cellWidth, row * cellHeight);
        }
        return positions;
    }
}
