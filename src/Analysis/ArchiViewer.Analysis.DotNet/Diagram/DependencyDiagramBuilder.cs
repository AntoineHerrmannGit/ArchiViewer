using System.Security.Cryptography;
using System.Text;
using ArchiViewer.Analysis.DotNet.Model;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Analysis.DotNet.Diagram;

/// <summary>Construit le diagramme de dépendances d’une solution analysée.</summary>
public interface IDependencyDiagramBuilder
{
    /// <summary>Diagramme ordinaire, modifiable, qui respecte les règles du format (coordonnées ≥ 0, groupes ≥ 2).</summary>
    DiagramDocument Build(SolutionModel solution, DependencyDiagramOptions? options = null);
}

/// <summary>
/// Diagramme en couches : chaque projet est placé au-dessus des projets dont il dépend, les paquets NuGet sur la
/// dernière rangée. Les liens vont du projet qui dépend vers sa dépendance. L’ordre dans chaque couche est affiné
/// par barycentres pour limiter les croisements ; l’optimiseur peut ensuite améliorer la disposition.
/// <para>
/// Le résultat est déterministe : les identifiants sont déduits des chemins (relatifs à la solution) et des
/// identifiants de paquets. Analyser deux fois la même solution donne le même document.
/// </para>
/// </summary>
public sealed class DependencyDiagramBuilder : IDependencyDiagramBuilder
{
    public const double Margin = 40;
    public const double HorizontalGap = 60;
    public const double LayerGap = 120;
    public const double WrappedRowGap = 50;

    // Estimation prudente de la taille du titre (14 px, semi-gras), valable aussi pour les polices larges
    // (Comic Sans MS, Verdana), et des marges intérieures d’une forme.
    private const double CharacterWidth = 9;
    private const double LineHeight = 19;
    private const double TextPadding = 36;
    private const double MinimumWidth = 160;
    private const double MaximumWidth = 420;
    private const double MinimumHeight = 64;
    private const double EllipseFactor = 1.35;

    public DiagramDocument Build(SolutionModel solution, DependencyDiagramOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(solution);
        options ??= DependencyDiagramOptions.Default;
        var solutionDirectory = Path.GetDirectoryName(solution.Path) ?? string.Empty;

        var projects = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
        var items = new List<Item>();
        foreach (var project in solution.Projects)
        {
            if ((!options.IncludeTestProjects && project.IsTestProject) || (!options.IncludeExternalProjects && !project.IsInSolution))
                continue;

            var item = new Item("projet:" + RelativeKey(solutionDirectory, project.Path), project.Name, project);
            projects[project.Path] = item;
            items.Add(item);
        }

        var packages = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
        var links = new List<Link>();
        foreach (var item in items.ToList())
        {
            var project = item.Project!;
            foreach (var reference in project.ProjectReferences)
            {
                if (projects.TryGetValue(reference, out var target) && target != item)
                    links.Add(new Link(item, target, null));
            }

            foreach (var package in project.PackageReferences.Where(package => options.IsPackageShown(package.Id)))
            {
                if (!packages.TryGetValue(package.Id, out var target))
                {
                    target = new Item("paquet:" + package.Id.ToLowerInvariant(), package.Id, null);
                    packages[package.Id] = target;
                }
                target.Versions.Add(package.Version);
                links.Add(new Link(item, target, package.Version));
            }
        }

        items.AddRange(packages.Values.OrderBy(package => package.Name, StringComparer.OrdinalIgnoreCase));
        foreach (var link in links)
        {
            link.Source.Dependencies.Add(link.Target);
            link.Target.Dependents.Add(link.Source);
        }

        var layers = BuildLayers(items);
        OrderLayers(layers);

        var document = new DiagramDocument { Title = string.IsNullOrWhiteSpace(solution.Name) ? DiagramDocument.UntitledTitle : solution.Name };
        foreach (var item in items)
            item.Node = CreateNode(item, options);

        Place(layers, options);
        AssignGroups(items, options);

        var layerOrder = 0;
        foreach (var link in links)
            document.Edges.Add(CreateEdge(link, layerOrder++));
        foreach (var item in items)
        {
            item.Node!.LayerOrder = layerOrder++;
            document.Nodes.Add(item.Node);
        }

        return document;
    }

    // ----- Couches -----

    /// <summary>
    /// Couche d’un projet = longueur du plus long chemin vers ses dépendances de projet ; les paquets forment la
    /// couche du bas. Une référence circulaire (invalide pour MSBuild) est ignorée pour le calcul.
    /// </summary>
    private static List<List<Item>> BuildLayers(List<Item> items)
    {
        var heights = new Dictionary<Item, int>();
        var visiting = new HashSet<Item>();

        int Height(Item item)
        {
            if (heights.TryGetValue(item, out var known))
                return known;
            if (!visiting.Add(item))
                return -1; // cycle

            var height = 0;
            foreach (var dependency in item.Dependencies.Where(dependency => dependency.IsProject))
                height = Math.Max(height, Height(dependency) + 1);

            visiting.Remove(item);
            heights[item] = height;
            return height;
        }

        var projectItems = items.Where(item => item.IsProject).ToList();
        foreach (var item in projectItems)
            Height(item);

        var layers = projectItems
            .GroupBy(item => heights[item])
            .OrderByDescending(group => group.Key)
            .Select(group => group.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList())
            .ToList();

        var packageLayer = items.Where(item => !item.IsProject).ToList();
        if (packageLayer.Count > 0)
            layers.Add(packageLayer);

        return layers;
    }

    /// <summary>Balayages par barycentres : vers le bas (d’après les dépendants), vers le haut, puis vers le bas.</summary>
    private static void OrderLayers(List<List<Item>> layers)
    {
        var positions = new Dictionary<Item, double>();
        void Index(List<Item> layer)
        {
            for (var index = 0; index < layer.Count; index++)
                positions[layer[index]] = (index + 0.5) / layer.Count;
        }

        void Sort(List<Item> layer, Func<Item, List<Item>> neighbours)
        {
            var keys = layer.ToDictionary(item => item, item =>
            {
                var placed = neighbours(item).Where(positions.ContainsKey).ToList();
                return placed.Count > 0 ? placed.Average(neighbour => positions[neighbour]) : positions[item];
            });
            var sorted = layer
                .OrderBy(item => keys[item])
                .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            layer.Clear();
            layer.AddRange(sorted);
            Index(layer);
        }

        layers.ForEach(Index);
        for (var pass = 0; pass < 3; pass++)
        {
            if (pass % 2 == 0)
            {
                for (var index = 1; index < layers.Count; index++)
                    Sort(layers[index], item => item.Dependents);
            }
            else
            {
                for (var index = layers.Count - 2; index >= 0; index--)
                    Sort(layers[index], item => item.Dependencies);
            }
        }
    }

    /// <summary>Rangées centrées les unes sous les autres ; une couche trop large est répartie sur plusieurs rangées.</summary>
    private static void Place(List<List<Item>> layers, DependencyDiagramOptions options)
    {
        var perRow = Math.Max(1, options.MaximumNodesPerRow);
        var rows = layers
            .Select(layer => layer.Chunk(perRow).Select(row => row.ToList()).ToList())
            .ToList();

        static double RowWidth(List<Item> row) => row.Sum(item => item.Node!.Width) + HorizontalGap * (row.Count - 1);
        var widest = rows.SelectMany(layerRows => layerRows).Select(RowWidth).DefaultIfEmpty(0).Max();

        var y = Margin;
        foreach (var layerRows in rows)
        {
            foreach (var row in layerRows)
            {
                var x = Margin + (widest - RowWidth(row)) / 2;
                var height = row.Max(item => item.Node!.Height);
                foreach (var item in row)
                {
                    item.Node!.X = Math.Round(x);
                    item.Node.Y = Math.Round(y + (height - item.Node.Height) / 2);
                    x += item.Node.Width + HorizontalGap;
                }
                y += height + WrappedRowGap;
            }
            y += LayerGap - WrappedRowGap;
        }
    }

    private static void AssignGroups(List<Item> items, DependencyDiagramOptions options)
    {
        if (!options.GroupBySolutionFolder)
            return;

        var folders = items
            .Where(item => item.Project is { IsInSolution: true, SolutionFolder: { Length: > 0 } })
            .GroupBy(item => item.Project!.SolutionFolder!, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() >= 2);
        foreach (var folder in folders)
        {
            var groupId = DeriveId("dossier:" + folder.Key.ToLowerInvariant());
            foreach (var item in folder)
                item.Node!.GroupId = groupId;
        }
    }

    // ----- Formes et liens -----

    private static DiagramNode CreateNode(Item item, DependencyDiagramOptions options)
    {
        var lines = new List<string> { item.Name };
        if (item.Project is { } project)
        {
            if (options.ShowTargetFrameworks && project.TargetFrameworks.Count > 0)
                lines.Add(string.Join(", ", project.TargetFrameworks));
            if (!project.IsLoaded)
                lines.Add("(introuvable)");
        }
        else if (item.Versions.Count == 1 && item.Versions.First() is { } version)
        {
            lines.Add(version);
        }

        var shape = item.IsProject ? DiagramShapeKind.Rectangle : DiagramShapeKind.Ellipse;
        var (width, height) = EstimateSize(lines, shape == DiagramShapeKind.Ellipse);
        var (fill, border, style) = item.Project switch
        {
            null => (ColorEnum.Amber100, ColorEnum.Amber500, LineStyle.Solid),
            { IsLoaded: false } => (ColorEnum.Red100, ColorEnum.Red500, LineStyle.Dashed),
            { IsInSolution: false } => (ColorEnum.Graphite100, ColorEnum.Graphite500, LineStyle.Dashed),
            { IsTestProject: true } => (ColorEnum.Sage100, ColorEnum.Sage500, LineStyle.Solid),
            _ => (ColorEnum.Blue100, ColorEnum.Blue500, LineStyle.Solid),
        };

        return new DiagramNode
        {
            Id = DeriveId(item.Key),
            Title = string.Join('\n', lines),
            Shape = shape,
            Width = width,
            Height = height,
            TextAlignment = DiagramTextAlignment.Center,
            FillColor = fill,
            BorderColor = border,
            // Fonds clairs : texte foncé fixe, lisible quel que soit le thème.
            TextColor = ColorEnum.Graphite500,
            BorderStyle = style,
            BorderThickness = 2,
            Filling = FillingStyle.Solid,
        };
    }

    private static DiagramEdge CreateEdge(Link link, int layerOrder)
    {
        var isPackage = !link.Target.IsProject;
        return new DiagramEdge
        {
            Id = DeriveId("lien:" + link.Source.Key + "→" + link.Target.Key),
            SourceId = link.Source.Node!.Id,
            TargetId = link.Target.Node!.Id,
            // La version n’apparaît sur le lien que si les projets n’utilisent pas tous la même.
            Label = isPackage && link.Target.Versions.Count > 1 ? link.Version ?? "?" : string.Empty,
            Direction = EdgeDirection.Forward,
            Routing = EdgeRouting.Straight,
            StrokeColor = isPackage ? ColorEnum.Amber500 : ColorEnum.Blue500,
            StrokeStyle = isPackage ? LineStyle.Dashed : LineStyle.Solid,
            LayerOrder = layerOrder,
        };
    }

    /// <summary>Taille estimée du titre, retours à la ligne compris, arrondie à la dizaine.</summary>
    private static (double Width, double Height) EstimateSize(IReadOnlyList<string> lines, bool ellipse)
    {
        var widest = lines.Max(line => line.Length) * CharacterWidth + TextPadding;
        var width = Math.Clamp(widest, MinimumWidth, MaximumWidth);
        var textWidth = width - TextPadding;
        var lineCount = lines.Sum(line => Math.Max(1, (int)Math.Ceiling(line.Length * CharacterWidth / textWidth)));
        var height = Math.Max(MinimumHeight, lineCount * LineHeight + TextPadding);
        if (ellipse)
        {
            width *= EllipseFactor;
            height *= EllipseFactor;
        }

        return (Math.Ceiling(width / 10) * 10, Math.Ceiling(height / 10) * 10);
    }

    // ----- Identifiants -----

    private static string RelativeKey(string solutionDirectory, string path) =>
        Path.GetRelativePath(solutionDirectory, path).Replace('\\', '/').ToLowerInvariant();

    /// <summary>Identifiant stable : empreinte de la clé.</summary>
    private static Guid DeriveId(string key) => new(MD5.HashData(Encoding.UTF8.GetBytes(key)));

    private sealed class Item(string key, string name, ProjectModel? project)
    {
        public string Key { get; } = key;
        public string Name { get; } = name;
        public ProjectModel? Project { get; } = project;
        public bool IsProject => Project is not null;
        public HashSet<string?> Versions { get; } = [];
        public List<Item> Dependencies { get; } = [];
        public List<Item> Dependents { get; } = [];
        public DiagramNode? Node { get; set; }
    }

    private sealed record Link(Item Source, Item Target, string? Version);
}
