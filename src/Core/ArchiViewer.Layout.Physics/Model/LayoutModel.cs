using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;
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

    private LayoutModel(DiagramDocument document, IEdgeLabelMeasurer labels)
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

        // Liens : copies dont les points de passage sont effacés, comme le fera l’éditeur en appliquant la mise en
        // page ; les points d’attache fixés restent (voir AnchorPruning). Les liens vers des formes inconnues sont
        // ignorés.
        var links = new List<LayoutLink>();
        foreach (var edge in document.Edges)
        {
            if (!Index.TryGetValue(edge.SourceId, out var source))
                continue;
            if (!Index.TryGetValue(edge.TargetId, out var target))
                continue;
            var copy = edge.Clone();
            copy.Waypoints = [];
            links.Add(new LayoutLink(copy, source, target, labels.Measure(copy.Label)));
        }
        Links = links;

        // Voisinage non orienté.
        _linked = new bool[Count * Count];
        var neighbors = Enumerable.Range(0, Count).Select(_ => new SortedSet<int>()).ToArray();
        foreach (var link in Links)
        {
            var target = link.Target;
            if (target == link.Source)
                continue;
            neighbors[link.Source].Add(target);
            neighbors[target].Add(link.Source);
            _linked[link.Source * Count + target] = true;
            _linked[target * Count + link.Source] = true;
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

    /// <summary>Copie : positions et formes copiées, structure (liens, groupes, satellites) partagée en lecture.</summary>
    private LayoutModel(LayoutModel source)
    {
        Nodes = source.Nodes.Select(node => node.Clone()).ToArray();
        Count = source.Count;
        Index = source.Index;
        Width = source.Width;
        Height = source.Height;
        CenterX = (double[])source.CenterX.Clone();
        CenterY = (double[])source.CenterY.Clone();
        InitialX = source.InitialX;
        InitialY = source.InitialY;
        AnchorX = (double[])source.AnchorX.Clone();
        AnchorY = (double[])source.AnchorY.Clone();
        Links = source.Links.Select(link => link with { Edge = link.Edge.Clone() }).ToArray();
        _linked = source._linked;
        Neighbors = source.Neighbors;
        GroupIndex = source.GroupIndex;
        GroupCount = source.GroupCount;
        (Owner, OffsetX, OffsetY) = (source.Owner, source.OffsetX, source.OffsetY);
        IsFreeText = source.IsFreeText;
        Movers = source.Movers;
        BlockIndex = source.BlockIndex;
    }

    /// <summary>
    /// Copie indépendante pour un autre fil : ses positions et ses formes placées lui sont propres (les points
    /// d’attache des liens aussi), le reste ne change pas pendant la recherche.
    /// </summary>
    public LayoutModel Clone() => new(this);

    /// <summary>
    /// Construit le modèle d’un document. Sans <paramref name="labels"/>, l’encombrement des libellés des liens
    /// est estimé (<see cref="EstimatedEdgeLabelMeasurer"/>).
    /// </summary>
    public static LayoutModel Build(DiagramDocument document, IEdgeLabelMeasurer? labels = null) =>
        new(document, labels ?? EstimatedEdgeLabelMeasurer.Instance);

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

    /// <summary>
    /// Déplace un corps mobile et son ancrage du même vecteur (sinon le ressort d’ancrage annulerait le déplacement).
    /// Les satellites ne sont pas resynchronisés : appeler <see cref="SyncSatellites"/> après une série de déplacements.
    /// </summary>
    public void MoveBody(int body, double dx, double dy)
    {
        CenterX[body] += dx;
        CenterY[body] += dy;
        AnchorX[body] += dx;
        AnchorY[body] += dy;
    }

    /// <summary>Place le centre d’un corps mobile en (x, y), son ancrage suivant le même déplacement.</summary>
    public void MoveBodyTo(int body, double x, double y) => MoveBody(body, x - CenterX[body], y - CenterY[body]);

    /// <summary>Échange les places (centres et ancrages) de deux corps mobiles.</summary>
    public void SwapBodies(int first, int second)
    {
        (CenterX[first], CenterX[second]) = (CenterX[second], CenterX[first]);
        (CenterY[first], CenterY[second]) = (CenterY[second], CenterY[first]);
        (AnchorX[first], AnchorX[second]) = (AnchorX[second], AnchorX[first]);
        (AnchorY[first], AnchorY[second]) = (AnchorY[second], AnchorY[first]);
    }

    /// <summary>Corps mobiles reliés à un corps mobile, directement ou par ses satellites (sans lui-même, triés).</summary>
    public IReadOnlyList<int> MoverNeighbors(int body)
    {
        var result = new SortedSet<int>();
        for (var index = 0; index < Count; index++)
        {
            if (Owner[index] != body)
                continue;
            foreach (var neighbor in Neighbors[index])
            {
                if (Owner[neighbor] != body)
                    result.Add(Owner[neighbor]);
            }
        }
        return result.ToArray();
    }

    /// <summary>
    /// Empreinte grossière de la disposition (positions arrondies au pixel), pour ne pas réessayer un mouvement
    /// depuis la même disposition. <see cref="HashCode"/> change d’un processus à l’autre : l’empreinte ne sert
    /// qu’à éviter des doublons, elle ne décide jamais du résultat.
    /// </summary>
    public int Fingerprint()
    {
        var hash = 17;
        foreach (var body in Movers)
        {
            hash = unchecked(hash * 31 + (int)Math.Round(CenterX[body]));
            hash = unchecked(hash * 31 + (int)Math.Round(CenterY[body]));
        }
        return hash;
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

    /// <summary>
    /// Coins supérieurs gauches des formes. L’éditeur garde des coordonnées positives : si une forme est passée
    /// en négatif, tout le diagramme est décalé du même vecteur, ce qui ne change pas la disposition.
    /// </summary>
    public Dictionary<Guid, Point2D> ToPositions()
    {
        var left = Enumerable.Range(0, Count).Min(index => CenterX[index] - Width[index] / 2);
        var top = Enumerable.Range(0, Count).Min(index => CenterY[index] - Height[index] / 2);
        return Positions(Math.Max(0, -left), Math.Max(0, -top));
    }

    /// <summary>Coins supérieurs gauches des formes, sans décalage (coordonnées éventuellement négatives).</summary>
    public Dictionary<Guid, Point2D> ToRawPositions() => Positions(0, 0);

    private Dictionary<Guid, Point2D> Positions(double shiftX, double shiftY)
    {
        var positions = new Dictionary<Guid, Point2D>(Count);
        for (var index = 0; index < Count; index++)
        {
            positions[Nodes[index].Id] = new Point2D(
                CenterX[index] - Width[index] / 2 + shiftX,
                CenterY[index] - Height[index] / 2 + shiftY);
        }
        return positions;
    }
}
