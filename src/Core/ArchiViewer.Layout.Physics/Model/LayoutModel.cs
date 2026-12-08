using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Physics.Clustering;

namespace ArchiViewer.Layout.Physics.Model;

/// <summary>
/// État du calcul : les formes vues comme des « corps » rectangulaires repérés par leur centre.
/// <para>
/// Vocabulaire :
/// <list type="bullet">
/// <item><b>Corps</b> : une forme du diagramme (indice 0..Count-1).</item>
/// <item><b>Satellite</b> : une forme Texte reliée à une autre forme. Elle garde exactement son décalage
/// par rapport à sa forme « porteuse », peut la chevaucher et se déplace avec elle (un titre reste collé à sa forme).</item>
/// <item><b>Propriétaire</b> : le corps qui se déplace réellement. C’est le corps lui-même, ou la forme porteuse
/// pour un satellite. Les forces subies par un satellite sont transmises à son propriétaire.</item>
/// <item><b>Mobile</b> : un corps qui est son propre propriétaire.</item>
/// </list>
/// </para>
/// Les positions sont des centres : les forces sont symétriques autour du centre, et l’échange de deux formes
/// de tailles différentes reste naturel (on échange leurs centres).
/// </summary>
internal sealed class LayoutModel
{
    private readonly bool[] _linked;

    private LayoutModel(DiagramDocument document)
    {
        Nodes = document.Nodes.Select(node => node.Clone()).ToArray();
        Count = Nodes.Length;
        Index = new Dictionary<Guid, int>(Count);
        for (var index = 0; index < Count; index++)
            Index[Nodes[index].Id] = index;

        Width = Nodes.Select(node => node.Width).ToArray();
        Height = Nodes.Select(node => node.Height).ToArray();
        CenterX = Nodes.Select(node => node.X + node.Width / 2).ToArray();
        CenterY = Nodes.Select(node => node.Y + node.Height / 2).ToArray();
        InitialX = (double[])CenterX.Clone();
        InitialY = (double[])CenterY.Clone();
        AnchorX = (double[])CenterX.Clone();
        AnchorY = (double[])CenterY.Clone();

        // Liens : copies dont les réglages manuels de tracé sont effacés, comme le fera l’éditeur
        // en appliquant la mise en page. Les liens vers des formes inconnues sont ignorés.
        var links = new List<LayoutLink>();
        foreach (var edge in document.Edges)
        {
            if (!Index.TryGetValue(edge.SourceId, out var source))
                continue;
            var targets = edge.GetTargetIds()
                .Where(Index.ContainsKey)
                .Select(id => Index[id])
                .ToArray();
            if (targets.Length == 0)
                continue;
            var copy = edge.Clone();
            copy.ClearRouteOffsets();
            links.Add(new LayoutLink(copy, source, targets));
        }
        Links = links;

        // Voisinage non orienté (un lien multi-cibles relie la source à chaque cible).
        _linked = new bool[Count * Count];
        var neighbors = Enumerable.Range(0, Count).Select(_ => new SortedSet<int>()).ToArray();
        foreach (var link in Links)
        {
            foreach (var target in link.Targets)
            {
                if (target == link.Source)
                    continue;
                neighbors[link.Source].Add(target);
                neighbors[target].Add(link.Source);
                _linked[link.Source * Count + target] = true;
                _linked[target * Count + link.Source] = true;
            }
        }
        Neighbors = neighbors.Select(set => (IReadOnlyList<int>)set.ToArray()).ToArray();

        // Groupes : indice compact par groupe, dans l’ordre de première apparition.
        var groups = new Dictionary<Guid, int>();
        GroupIndex = new int[Count];
        for (var index = 0; index < Count; index++)
        {
            if (Nodes[index].GroupId is { } groupId)
            {
                if (!groups.TryGetValue(groupId, out var group))
                    groups[groupId] = group = groups.Count;
                GroupIndex[index] = group;
            }
            else
            {
                GroupIndex[index] = -1;
            }
        }
        GroupCount = groups.Count;

        (Owner, OffsetX, OffsetY) = FindSatellites();
        IsFreeText = Enumerable.Range(0, Count).Select(index => Nodes[index].IsText && Neighbors[index].Count == 0).ToArray();
        Movers = Enumerable.Range(0, Count).Where(index => Owner[index] == index).ToArray();
        BlockIndex = AdjacencyOrdering.FindBlocks(Neighbors);
    }

    public static LayoutModel Build(DiagramDocument document) => new(document);

    /// <summary>Copies des formes (seules leurs dimensions et leur nature servent au calcul).</summary>
    public DiagramNode[] Nodes { get; }

    public int Count { get; }

    public Dictionary<Guid, int> Index { get; }

    public double[] Width { get; }
    public double[] Height { get; }

    /// <summary>Centre courant de chaque forme.</summary>
    public double[] CenterX { get; }
    public double[] CenterY { get; }

    /// <summary>Centre de départ : sert à mesurer l’éloignement dans l’évaluation.</summary>
    public double[] InitialX { get; }
    public double[] InitialY { get; }

    /// <summary>
    /// Point vers lequel le ressort d’ancrage tire la forme. Au départ c’est la position initiale ;
    /// un échange accepté échange aussi les ancrages, sinon le ressort annulerait l’échange.
    /// </summary>
    public double[] AnchorX { get; }
    public double[] AnchorY { get; }

    public IReadOnlyList<LayoutLink> Links { get; }

    /// <summary>Formes reliées à chaque forme (sans doublon, triées).</summary>
    public IReadOnlyList<int>[] Neighbors { get; }

    /// <summary>Indice du groupe de chaque forme, ou -1.</summary>
    public int[] GroupIndex { get; }

    public int GroupCount { get; }

    /// <summary>Famille de la matrice d’adjacence de chaque forme, ou -1 si elle est seule.</summary>
    public int[] BlockIndex { get; }

    /// <summary>Corps qui porte chaque forme (elle-même, ou la forme porteuse d’un satellite).</summary>
    public int[] Owner { get; }

    /// <summary>Décalage fixe d’un satellite par rapport au centre de son porteur (0 pour les autres).</summary>
    public double[] OffsetX { get; }
    public double[] OffsetY { get; }

    /// <summary>Vrai pour une forme Texte reliée à rien : elle est très libre (ancrage faible).</summary>
    public bool[] IsFreeText { get; }

    /// <summary>Corps qui se déplacent réellement (propriétaires d’eux-mêmes), dans l’ordre des formes.</summary>
    public int[] Movers { get; }

    public bool AreLinked(int first, int second) => _linked[first * Count + second];

    /// <summary>Vrai si les deux formes se déplacent ensemble (même propriétaire) : elles peuvent se chevaucher.</summary>
    public bool MoveTogether(int first, int second) => Owner[first] == Owner[second];

    /// <summary>Remet chaque satellite à son décalage fixe par rapport à son porteur.</summary>
    public void SyncSatellites()
    {
        for (var index = 0; index < Count; index++)
        {
            var owner = Owner[index];
            if (owner == index)
                continue;
            CenterX[index] = CenterX[owner] + OffsetX[index];
            CenterY[index] = CenterY[owner] + OffsetY[index];
        }
    }

    public Rect2D GetRect(int index) => new(
        CenterX[index] - Width[index] / 2,
        CenterY[index] - Height[index] / 2,
        Width[index],
        Height[index]);

    /// <summary>Copie de la forme placée à sa position courante (pour le calcul exact des liens).</summary>
    public DiagramNode PlacedNode(int index)
    {
        var node = Nodes[index];
        node.X = CenterX[index] - Width[index] / 2;
        node.Y = CenterY[index] - Height[index] / 2;
        return node;
    }

    public LayoutSnapshot Snapshot() => new(
        (double[])CenterX.Clone(), (double[])CenterY.Clone(), (double[])AnchorX.Clone(), (double[])AnchorY.Clone());

    public void Restore(LayoutSnapshot snapshot)
    {
        snapshot.CenterX.CopyTo(CenterX, 0);
        snapshot.CenterY.CopyTo(CenterY, 0);
        snapshot.AnchorX.CopyTo(AnchorX, 0);
        snapshot.AnchorY.CopyTo(AnchorY, 0);
    }

    /// <summary>
    /// Une forme Texte reliée à au moins une forme qui n’est pas un texte devient le satellite de la plus proche
    /// d’entre elles (écart de bord à bord au départ ; à égalité, la première dans l’ordre du document).
    /// Les formes porteuses ne sont jamais des textes : il n’y a donc pas de chaîne de satellites.
    /// </summary>
    private (int[] Owner, double[] OffsetX, double[] OffsetY) FindSatellites()
    {
        var owner = Enumerable.Range(0, Count).ToArray();
        var offsetX = new double[Count];
        var offsetY = new double[Count];
        for (var index = 0; index < Count; index++)
        {
            if (!Nodes[index].IsText)
                continue;

            var carrier = -1;
            var bestGap = double.PositiveInfinity;
            foreach (var neighbor in Neighbors[index])
            {
                if (Nodes[neighbor].IsText)
                    continue;
                var gap = Geometry2D.Gap(GetRect(index), GetRect(neighbor));
                if (gap < bestGap)
                {
                    bestGap = gap;
                    carrier = neighbor;
                }
            }

            if (carrier < 0)
                continue;
            owner[index] = carrier;
            offsetX[index] = CenterX[index] - CenterX[carrier];
            offsetY[index] = CenterY[index] - CenterY[carrier];
        }
        return (owner, offsetX, offsetY);
    }
}

/// <summary>Un lien : sa copie (tracé réinitialisé), l’indice de sa source et ceux de ses cibles.</summary>
internal sealed record LayoutLink(DiagramEdge Edge, int Source, int[] Targets)
{
    /// <summary>Source puis cibles (sans doublon).</summary>
    public IEnumerable<int> Ends => Targets.Prepend(Source).Distinct();
}

/// <summary>Copie des positions et des ancrages, pour essayer un mouvement puis revenir en arrière.</summary>
internal sealed record LayoutSnapshot(double[] CenterX, double[] CenterY, double[] AnchorX, double[] AnchorY);
