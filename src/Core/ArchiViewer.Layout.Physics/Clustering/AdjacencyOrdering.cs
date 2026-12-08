namespace ArchiViewer.Layout.Physics.Clustering;

/// <summary>
/// « Diagonalisation par blocs » de la matrice d’adjacence du diagramme, uniquement par échanges de lignes et de colonnes.
/// <para>
/// La matrice A vaut 1 en (i, j) si les formes i et j sont reliées. Réordonner les formes revient à appliquer
/// la <b>même</b> permutation aux lignes et aux colonnes (sinon la ligne i et la colonne i ne désigneraient plus
/// la même forme). Une bonne permutation rassemble les 1 près de la diagonale : les formes très reliées entre elles
/// deviennent voisines dans l’ordre et forment des blocs carrés sur la diagonale, c’est-à-dire des « familles ».
/// </para>
/// <para>
/// Comme demandé, le calcul n’utilise ni multiplication ni division : seulement des parcours, des échanges,
/// des additions, des soustractions et des comparaisons.
/// </para>
/// <list type="number">
/// <item>Ordre de départ par Cuthill–McKee : parcours en largeur depuis la forme la moins reliée,
/// les voisins étant visités du moins relié au plus relié. Cet ordre réduit déjà la « largeur de bande ».</item>
/// <item>Affinage par échanges : on échange deux formes (deux lignes et les deux colonnes correspondantes)
/// tant que cela réduit la somme, sur tous les liens, de l’écart entre les rangs des deux formes reliées
/// (Σ |rang(u) − rang(v)|, l’« arrangement linéaire »).</item>
/// <item>Découpage en blocs : on coupe l’ordre là où presque aucun lien ne passe d’un côté à l’autre.</item>
/// </list>
/// </summary>
internal static class AdjacencyOrdering
{
    /// <summary>Taille minimale d’une famille : en dessous, on ne coupe pas (sauf là où aucun lien ne passe).</summary>
    public const int MinimumBlockSize = 3;

    /// <summary>Nombre maximal de passes d’échanges (chaque passe essaie toutes les paires).</summary>
    public const int MaximumRefinementPasses = 20;

    /// <summary>Nombre de liens tolérés à travers une coupure entre deux familles.</summary>
    public const int MaximumLinksAcrossCut = 1;

    /// <summary>Famille de chaque forme, ou -1 pour une forme seule dans sa famille.</summary>
    public static int[] FindBlocks(IReadOnlyList<int>[] neighbors)
    {
        var order = Order(neighbors);
        return SplitIntoBlocks(order, neighbors);
    }

    /// <summary>Ordre des formes (ordre[rang] = forme) qui rapproche les formes reliées.</summary>
    public static int[] Order(IReadOnlyList<int>[] neighbors)
    {
        var order = CuthillMcKee(neighbors);
        Refine(order, neighbors);
        return order;
    }

    /// <summary>Matrice réordonnée (utile pour comprendre ou tester le résultat) : A'[i, j] = A[ordre[i], ordre[j]].</summary>
    public static bool[,] ReorderedMatrix(int[] order, IReadOnlyList<int>[] neighbors)
    {
        var count = order.Length;
        var rank = Ranks(order);
        var matrix = new bool[count, count];
        for (var node = 0; node < count; node++)
        {
            foreach (var neighbor in neighbors[node])
                matrix[rank[node], rank[neighbor]] = true;
        }
        return matrix;
    }

    /// <summary>Σ |rang(u) − rang(v)| sur tous les liens (chaque lien compté deux fois, ce qui ne change pas les comparaisons).</summary>
    public static int LinearArrangementCost(int[] order, IReadOnlyList<int>[] neighbors)
    {
        var rank = Ranks(order);
        var cost = 0;
        for (var node = 0; node < order.Length; node++)
        {
            foreach (var neighbor in neighbors[node])
                cost += Math.Abs(rank[node] - rank[neighbor]);
        }
        return cost;
    }

    private static int[] CuthillMcKee(IReadOnlyList<int>[] neighbors)
    {
        var count = neighbors.Length;
        var visited = new bool[count];
        var order = new List<int>(count);
        while (order.Count < count)
        {
            // Départ : la forme non visitée la moins reliée (à égalité, la première).
            var start = -1;
            for (var node = 0; node < count; node++)
            {
                if (!visited[node] && (start < 0 || neighbors[node].Count < neighbors[start].Count))
                    start = node;
            }

            var queue = new Queue<int>();
            queue.Enqueue(start);
            visited[start] = true;
            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                order.Add(node);
                foreach (var neighbor in neighbors[node]
                             .Where(neighbor => !visited[neighbor])
                             .OrderBy(neighbor => neighbors[neighbor].Count)
                             .ThenBy(neighbor => neighbor))
                {
                    visited[neighbor] = true;
                    queue.Enqueue(neighbor);
                }
            }
        }
        return order.ToArray();
    }

    /// <summary>
    /// Échanges de deux rangs (ligne et colonne ensemble) tant que l’arrangement linéaire diminue.
    /// Le gain d’un échange ne dépend que des voisins des deux formes échangées.
    /// </summary>
    private static void Refine(int[] order, IReadOnlyList<int>[] neighbors)
    {
        var count = order.Length;
        var rank = Ranks(order);
        var improved = true;
        for (var pass = 0; improved && pass < MaximumRefinementPasses; pass++)
        {
            improved = false;
            for (var first = 0; first < count; first++)
            {
                for (var second = first + 1; second < count; second++)
                {
                    var u = order[first];
                    var v = order[second];
                    var delta = 0;
                    foreach (var w in neighbors[u])
                    {
                        if (w != v)
                            delta += Math.Abs(rank[w] - second) - Math.Abs(rank[w] - first);
                    }
                    foreach (var w in neighbors[v])
                    {
                        if (w != u)
                            delta += Math.Abs(rank[w] - first) - Math.Abs(rank[w] - second);
                    }
                    if (delta >= 0)
                        continue;

                    (order[first], order[second]) = (v, u);
                    rank[u] = second;
                    rank[v] = first;
                    improved = true;
                }
            }
        }
    }

    /// <summary>
    /// Parcourt l’ordre en tenant le compte des liens qui traversent la coupure après chaque rang
    /// (+ les liens vers la suite, − les liens vers le début). On coupe là où aucun lien ne passe,
    /// ou là où au plus <see cref="MaximumLinksAcrossCut"/> lien passe si les deux côtés restent assez grands.
    /// </summary>
    private static int[] SplitIntoBlocks(int[] order, IReadOnlyList<int>[] neighbors)
    {
        var count = order.Length;
        var rank = Ranks(order);
        var block = new int[count];
        var blockStart = 0;
        var blockNumber = 0;
        var linksAcross = 0;
        for (var position = 0; position < count; position++)
        {
            var node = order[position];
            foreach (var neighbor in neighbors[node])
            {
                if (rank[neighbor] > position)
                    linksAcross++;
                else if (rank[neighbor] < position)
                    linksAcross--;
            }
            block[node] = blockNumber;

            var size = position - blockStart + 1;
            var remaining = count - position - 1;
            var cut = remaining > 0 &&
                      (linksAcross == 0 ||
                       (linksAcross <= MaximumLinksAcrossCut && size >= MinimumBlockSize && remaining >= MinimumBlockSize));
            if (!cut)
                continue;
            blockNumber++;
            blockStart = position + 1;
        }

        // Une famille d’une seule forme n’apporte rien : -1.
        var sizes = new int[blockNumber + 1];
        foreach (var value in block)
            sizes[value]++;
        for (var node = 0; node < count; node++)
        {
            if (sizes[block[node]] < 2)
                block[node] = -1;
        }
        return block;
    }

    private static int[] Ranks(int[] order)
    {
        var rank = new int[order.Length];
        for (var position = 0; position < order.Length; position++)
            rank[order[position]] = position;
        return rank;
    }
}
