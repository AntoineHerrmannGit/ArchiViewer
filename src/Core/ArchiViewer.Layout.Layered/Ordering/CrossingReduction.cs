using ArchiViewer.Layout.Layered.Model;
using ArchiViewer.Layout.Layered.Recording;

namespace ArchiViewer.Layout.Layered.Ordering;

/// <summary>
/// Ordre des sommets dans chaque étage, pour réduire les croisements : balayages alternés vers le bas et vers le haut
/// (médiane des voisins), échanges de voisins tant qu’ils retirent des croisements, puis tamisage (chaque sommet
/// essaie toutes les places de son étage). Plusieurs ordres de départ : celui du document, celui de la disposition
/// actuelle et quelques ordres mélangés à graine fixe ; le meilleur ordre rencontré est gardé. Entièrement
/// déterministe.
/// </summary>
internal sealed class CrossingReduction(LayeredGraph graph, LayeredLayoutOptions options)
{
    private readonly int[] _position = new int[graph.Vertices.Count];

    /// <summary>
    /// Meilleur ordre trouvé depuis chaque départ, sans doublon, du moins au plus croisé (compté entre étages). Le
    /// moteur les compare ensuite sur le tracé final. <paramref name="onStartDone"/> reçoit la part des départs
    /// traités ; <paramref name="recorder"/>, facultatif, les ordres essayés par chaque départ. Chaque candidat donne le
    /// rang du premier départ qui l’a trouvé.
    /// </summary>
    public IReadOnlyList<(List<List<int>> Order, int Start)> Candidates(
        IReadOnlyList<double> initialX, CancellationToken cancellationToken, Action<double>? onStartDone = null,
        OrderRecorder? recorder = null)
    {
        var starts = new List<Func<int, double>> { vertex => graph.Vertices[vertex].Order, vertex => initialX[vertex] };
        for (var seed = 1; seed <= options.ShuffledStarts; seed++)
        {
            var copy = seed;
            starts.Add(vertex => Scramble(vertex, copy));
        }

        var candidates = new List<(List<List<int>> Order, int Count, int Start)>();
        for (var index = 0; index < starts.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            recorder?.BeginStart();
            InitialOrder(starts[index]);
            recorder?.Record(OrderRecorder.Initial, Snapshot());
            var (order, count) = Sweep(cancellationToken, recorder);
            if (!candidates.Any(candidate => candidate.Order.Zip(order).All(pair => pair.First.SequenceEqual(pair.Second))))
                candidates.Add((order, count, index));
            onStartDone?.Invoke((double)(index + 1) / starts.Count);
        }
        return candidates.OrderBy(candidate => candidate.Count).Select(candidate => (candidate.Order, candidate.Start)).ToList();
    }

    /// <summary>Applique un ordre des étages au graphe.</summary>
    public void Use(List<List<int>> order)
    {
        for (var rank = 0; rank < graph.Ranks.Count; rank++)
            Reorder(rank, order[rank].ToList());
    }

    /// <summary>Nombre total de croisements entre étages voisins pour l’ordre actuel.</summary>
    public int CountCrossings()
    {
        UpdatePositions();
        var total = 0;
        for (var rank = 0; rank + 1 < graph.Ranks.Count; rank++)
            total += CountBetween(rank);
        return total;
    }

    /// <summary>Étage du haut selon la clé ; chaque étage suivant selon la médiane de ses voisins du dessus.</summary>
    private void InitialOrder(Func<int, double> key)
    {
        Reorder(0, graph.Ranks[0].OrderBy(key).ThenBy(vertex => vertex).ToList());
        for (var rank = 1; rank < graph.Ranks.Count; rank++)
        {
            UpdatePositions();
            Reorder(rank, graph.Ranks[rank]
                .OrderBy(vertex => graph.Up[vertex].Count == 0
                    ? double.MaxValue
                    : Median(graph.Up[vertex].Select(segment => _position[graph.Segments[segment].Upper])))
                .ThenBy(key).ThenBy(vertex => vertex).ToList());
        }
    }

    private void Reorder(int rank, List<int> order)
    {
        graph.Ranks[rank].Clear();
        graph.Ranks[rank].AddRange(order);
    }

    private (List<List<int>> Order, int Count) Sweep(CancellationToken cancellationToken, OrderRecorder? recorder)
    {
        Transpose();
        Sift();
        Transpose();
        var best = Snapshot();
        recorder?.Record(OrderRecorder.Transposed, best);
        var bestCount = CountCrossings();
        var stale = 0;
        for (var sweep = 0; sweep < options.MaxSweeps && bestCount > 0 && stale < options.PatienceSweeps; sweep++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (sweep % 2 == 0)
            {
                for (var rank = 1; rank < graph.Ranks.Count; rank++)
                    SortByMedian(rank, upward: true);
            }
            else
            {
                for (var rank = graph.Ranks.Count - 2; rank >= 0; rank--)
                    SortByMedian(rank, upward: false);
            }
            Transpose();
            Sift();
            Transpose();

            var count = CountCrossings();
            if (count < bestCount)
            {
                best = Snapshot();
                bestCount = count;
                stale = 0;
                recorder?.Record(OrderRecorder.Sweep, best);
            }
            else
            {
                stale++;
            }
        }
        return (best, bestCount);
    }

    /// <summary>
    /// Trie un étage selon la médiane des positions des voisins de l’étage du dessus (ou du dessous) ; un sommet sans
    /// voisin de ce côté garde sa place.
    /// </summary>
    private void SortByMedian(int rank, bool upward)
    {
        UpdatePositions();
        var order = graph.Ranks[rank];
        var medians = order.ToDictionary(vertex => vertex, vertex =>
        {
            var segments = upward ? graph.Up[vertex] : graph.Down[vertex];
            return segments.Count == 0
                ? (double?)null
                : Median(segments.Select(segment => _position[upward ? graph.Segments[segment].Upper : graph.Segments[segment].Lower]));
        });

        var movable = order.Where(vertex => medians[vertex] is not null)
            .OrderBy(vertex => medians[vertex]).ThenBy(vertex => _position[vertex]).ToList();
        var next = 0;
        for (var slot = 0; slot < order.Count; slot++)
        {
            if (medians[order[slot]] is not null)
                order[slot] = movable[next++];
        }
    }

    /// <summary>Échange deux voisins d’un étage tant que cela retire des croisements.</summary>
    private void Transpose()
    {
        UpdatePositions();
        var improved = true;
        for (var pass = 0; improved && pass < 32; pass++)
        {
            improved = false;
            foreach (var order in graph.Ranks)
            {
                for (var index = 0; index + 1 < order.Count; index++)
                {
                    var (left, right) = (order[index], order[index + 1]);
                    if (PairCrossings(right, left) >= PairCrossings(left, right))
                        continue;

                    (order[index], order[index + 1]) = (right, left);
                    (_position[left], _position[right]) = (_position[right], _position[left]);
                    improved = true;
                }
            }
        }
    }

    /// <summary>
    /// Tamisage : chaque sommet, tour à tour, est retiré de son étage puis remis à la place qui croise le moins avec
    /// les étages voisins (à égalité, sa place d’origine).
    /// </summary>
    private void Sift()
    {
        UpdatePositions();
        foreach (var order in graph.Ranks)
        {
            if (order.Count < 3)
                continue;

            foreach (var vertex in order.ToList())
            {
                var original = order.IndexOf(vertex);
                order.RemoveAt(original);

                // Coût de la place « slot » : sommets à gauche (u, vertex), sommets à droite (vertex, u).
                var cost = order.Sum(other => PairCrossings(vertex, other));
                var best = original;
                var bestCost = int.MaxValue;
                for (var slot = 0; slot <= order.Count; slot++)
                {
                    if (slot > 0)
                        cost += PairCrossings(order[slot - 1], vertex) - PairCrossings(vertex, order[slot - 1]);
                    if (cost < bestCost || (cost == bestCost && slot == original))
                    {
                        best = slot;
                        bestCost = cost;
                    }
                }
                order.Insert(best, vertex);
            }
            for (var index = 0; index < order.Count; index++)
                _position[order[index]] = index;
        }
    }

    /// <summary>Croisements entre les morceaux de deux sommets voisins quand <paramref name="left"/> est à gauche.</summary>
    private int PairCrossings(int left, int right)
    {
        var count = 0;
        foreach (var a in graph.Up[left])
        {
            foreach (var b in graph.Up[right])
            {
                if (_position[graph.Segments[a].Upper] > _position[graph.Segments[b].Upper])
                    count++;
            }
        }
        foreach (var a in graph.Down[left])
        {
            foreach (var b in graph.Down[right])
            {
                if (_position[graph.Segments[a].Lower] > _position[graph.Segments[b].Lower])
                    count++;
            }
        }
        return count;
    }

    private int CountBetween(int rank)
    {
        var pairs = graph.Ranks[rank]
            .SelectMany(vertex => graph.Down[vertex])
            .Select(segment => (Upper: _position[graph.Segments[segment].Upper], Lower: _position[graph.Segments[segment].Lower]))
            .ToList();
        var count = 0;
        for (var first = 0; first < pairs.Count; first++)
        {
            for (var second = first + 1; second < pairs.Count; second++)
            {
                var (a, b) = (pairs[first], pairs[second]);
                if ((a.Upper < b.Upper && a.Lower > b.Lower) || (a.Upper > b.Upper && a.Lower < b.Lower))
                    count++;
            }
        }
        return count;
    }

    private void UpdatePositions()
    {
        foreach (var order in graph.Ranks)
        {
            for (var index = 0; index < order.Count; index++)
                _position[order[index]] = index;
        }
    }

    private List<List<int>> Snapshot() => graph.Ranks.Select(order => order.ToList()).ToList();

    /// <summary>Clé pseudo-aléatoire fixe d’un sommet pour un départ mélangé (SplitMix64).</summary>
    private static double Scramble(int vertex, int seed)
    {
        unchecked
        {
            var z = (ulong)vertex * 0x9E3779B97F4A7C15UL + (ulong)seed * 0xD1B54A32D192ED03UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return (z ^ (z >> 31)) >> 11;
        }
    }

    private static double Median(IEnumerable<int> values)
    {
        var sorted = values.Order().ToArray();
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2.0;
    }
}
