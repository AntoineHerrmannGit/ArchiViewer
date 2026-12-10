using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ArchiViewer.Analysis.DotNet.Model;
using ArchiViewer.Analysis.Text;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Analysis.DotNet.Diagram;

/// <summary>
/// Diagramme en couches : chaque projet est placé au-dessus des projets dont il dépend. Les paquets NuGet
/// figurent dans la forme du projet qui les déclare (une note : le projet en titre, ses paquets en dessous) ; un
/// projet sans paquet affiché est un rectangle. Les liens, en tracé Manhattan, vont du projet qui dépend vers sa
/// dépendance. L’ordre dans chaque couche est affiné par barycentres pour limiter les croisements ; l’optimiseur
/// peut ensuite améliorer la disposition.
/// <para>
/// Le résultat est déterministe : les identifiants sont déduits des chemins (relatifs à la solution) et des
/// noms des dossiers de solution. Analyser deux fois la même solution donne le même document.
/// </para>
/// <para>
/// La taille des formes suit la place occupée par leur texte, mesurée par <see cref="IAnalysisTextMeasurer"/>
/// (dans l’application : la police du diagramme).
/// </para>
/// </summary>
/// <param name="text">Mesure du texte des formes.</param>
public sealed class DependencyDiagramBuilder(IAnalysisTextMeasurer text) : IDependencyDiagramBuilder
{
    /// <summary>Refus d’une solution dont les projets se référencent en boucle ; {0} : « A → B → A ».</summary>
    public const string CycleMessage = "la solution contient une dépendance circulaire entre projets ({0})";

    public const double Margin = 40;
    public const double HorizontalGap = 60;
    public const double LayerGap = 120;
    public const double WrappedRowGap = 50;

    // Titre en 14 px semi-gras, paquets en 12 px (voir AnalysisTextStyle). La hauteur d’une note est aussi
    // recalculée à l’ouverture avec la police réelle.
    private const double NotePadding = 10;
    private const double NoteSeparatorSpacing = 13;
    // Largeur laissée au titre d’un rectangle par le canevas : largeur − 48 (marge, intérieur et bordure) ; celle
    // d’une note : largeur − 2 × NotePadding. Une petite réserve absorbe les arrondis de l’affichage.
    private const double RectangleTextInset = 48;
    private const double NoteTextInset = 2 * NotePadding;
    private const double MeasureSlack = 4;
    // Hauteur ajoutée au titre d’un rectangle (marges haut et bas).
    private const double RectangleVerticalPadding = 36;
    private const double MinimumWidth = 160;
    private const double MaximumWidth = 420;
    private const double MinimumHeight = 64;

    public DiagramDocument Build(SolutionModel solution, DependencyDiagramOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(solution);
        options ??= DependencyDiagramOptions.Default;
        var solutionDirectory = Path.GetDirectoryName(solution.Path) ?? string.Empty;

        var projects = new Dictionary<string, DependencyItem>(StringComparer.OrdinalIgnoreCase);
        var items = new List<DependencyItem>();
        foreach (var project in solution.Projects.Where(options.IsProjectShown))
        {
            var packages = project.PackageReferences
                .Where(package => options.IsPackageShown(package.Id))
                .DistinctBy(package => package.Id, StringComparer.OrdinalIgnoreCase)
                .OrderBy(package => package.Id, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var item = new DependencyItem("projet:" + RelativeKey(solutionDirectory, project.Path), project, packages);
            projects[project.Path] = item;
            items.Add(item);
        }

        var links = new List<DependencyLink>();
        foreach (var item in items)
        {
            foreach (var reference in item.Project.ProjectReferences)
            {
                if (projects.TryGetValue(reference, out var target) && target != item)
                {
                    links.Add(new DependencyLink(item, target));
                    item.Dependencies.Add(target);
                    target.Dependents.Add(item);
                }
            }
        }

        var layers = BuildLayers(items);
        OrderLayers(layers);

        var document = new DiagramDocument
        {
            Title = string.IsNullOrWhiteSpace(solution.Name) ? DiagramDocument.UntitledTitle : solution.Name,
            Kind = DiagramKind.Dependencies
        };
        // Palette établie sur tous les projets de la solution : un dossier garde sa couleur quels que soient les
        // projets affichés.
        var palette = new SolutionFolderPalette(solution.Projects.Where(project => project.IsInSolution).Select(project => project.SolutionFolder));
        foreach (var item in items)
            item.Node = CreateNode(item, options, palette);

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

        if (DependencyGraph.FindCycle(document) is { } cycle)
            throw new InvalidDataException(string.Format(CultureInfo.CurrentCulture, CycleMessage, cycle.Description));
        return document;
    }

    // ----- Couches -----

    /// <summary>
    /// Couche d’un projet = longueur du plus long chemin vers ses dépendances. Une référence circulaire (invalide
    /// pour MSBuild) est ignorée ici ; le diagramme est ensuite refusé.
    /// </summary>
    private static List<List<DependencyItem>> BuildLayers(List<DependencyItem> items)
    {
        var heights = new Dictionary<DependencyItem, int>();
        var visiting = new HashSet<DependencyItem>();

        int Height(DependencyItem item)
        {
            if (heights.TryGetValue(item, out var known))
                return known;
            if (!visiting.Add(item))
                return -1; // cycle

            var height = 0;
            foreach (var dependency in item.Dependencies)
                height = Math.Max(height, Height(dependency) + 1);

            visiting.Remove(item);
            heights[item] = height;
            return height;
        }

        foreach (var item in items)
            Height(item);

        return items
            .GroupBy(item => heights[item])
            .OrderByDescending(group => group.Key)
            .Select(group => group.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList())
            .ToList();
    }

    /// <summary>Balayages par barycentres : vers le bas (d’après les dépendants), vers le haut, puis vers le bas.</summary>
    private static void OrderLayers(List<List<DependencyItem>> layers)
    {
        var positions = new Dictionary<DependencyItem, double>();
        void Index(List<DependencyItem> layer)
        {
            for (var index = 0; index < layer.Count; index++)
                positions[layer[index]] = (index + 0.5) / layer.Count;
        }

        void Sort(List<DependencyItem> layer, Func<DependencyItem, List<DependencyItem>> neighbours)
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
    private static void Place(List<List<DependencyItem>> layers, DependencyDiagramOptions options)
    {
        var perRow = Math.Max(1, options.MaximumNodesPerRow);
        var rows = layers
            .Select(layer => layer.Chunk(perRow).Select(row => row.ToList()).ToList())
            .ToList();

        static double RowWidth(List<DependencyItem> row) => row.Sum(item => item.Node!.Width) + HorizontalGap * (row.Count - 1);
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

    private static void AssignGroups(List<DependencyItem> items, DependencyDiagramOptions options)
    {
        if (!options.GroupBySolutionFolder)
            return;

        var folders = items
            .Where(item => item.Project is { IsInSolution: true, SolutionFolder: { Length: > 0 } })
            .GroupBy(item => item.Project.SolutionFolder!, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() >= 2);
        foreach (var folder in folders)
        {
            var groupId = DeriveId("dossier:" + folder.Key.ToLowerInvariant());
            foreach (var item in folder)
                item.Node!.GroupId = groupId;
        }
    }

    // ----- Formes et liens -----

    private DiagramNode CreateNode(DependencyItem item, DependencyDiagramOptions options, SolutionFolderPalette palette)
    {
        var project = item.Project;
        var title = new List<string> { item.Name };
        if (options.ShowTargetFrameworks && project.TargetFrameworks.Count > 0)
            title.Add(string.Join(", ", project.TargetFrameworks));
        if (!project.IsLoaded)
            title.Add("(introuvable)");
        var body = item.Packages
            .Select(package => package.Version is { } version ? $"{package.Id} {version}" : package.Id)
            .ToList();

        var folderColors = options.ColorBySolutionFolder ? palette.ColorsOf(project.SolutionFolder) : null;
        var (fill, border, style) = project switch
        {
            { IsLoaded: false } => (ColorEnum.Red100, ColorEnum.Red500, LineStyle.Dashed),
            { IsInSolution: false } => (ColorEnum.Graphite100, ColorEnum.Graphite500, LineStyle.Dashed),
            _ when folderColors is { } colors => (colors.Fill, colors.Border, LineStyle.Solid),
            { IsTestProject: true } when !options.ColorBySolutionFolder => (ColorEnum.Sage100, ColorEnum.Sage500, LineStyle.Solid),
            _ => (ColorEnum.Blue100, ColorEnum.Blue500, LineStyle.Solid),
        };
        var (width, height) = MeasureSize(title, body);

        return new DiagramNode
        {
            Id = DeriveId(item.Key),
            Title = string.Join('\n', title),
            Body = string.Join('\n', body),
            ShowBodySeparator = body.Count > 0,
            Shape = body.Count > 0 ? DiagramShapeKind.Note : DiagramShapeKind.Rectangle,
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

    private static DiagramEdge CreateEdge(DependencyLink link, int layerOrder) => new()
    {
        Id = DeriveId("lien:" + link.Source.Key + "→" + link.Target.Key),
        SourceId = link.Source.Node!.Id,
        TargetId = link.Target.Node!.Id,
        Label = string.Empty,
        Direction = EdgeDirection.Forward,
        // Tracé Manhattan : les liens contournent mieux les formes qu’en ligne droite, et l’optimiseur évalue ce
        // tracé réel.
        Routing = EdgeRouting.Manhattan,
        StrokeColor = ColorEnum.Blue500,
        StrokeStyle = LineStyle.Solid,
        LayerOrder = layerOrder,
    };

    /// <summary>
    /// Taille mesurée, retours à la ligne compris, arrondie à la dizaine : le titre seul (rectangle), ou le titre,
    /// la séparation et la liste des paquets (note). La largeur suit la ligne la plus longue, dans les limites
    /// <see cref="MinimumWidth"/> et <see cref="MaximumWidth"/> ; au-delà, le texte passe à la ligne.
    /// </summary>
    private (double Width, double Height) MeasureSize(IReadOnlyList<string> title, IReadOnlyList<string> body)
    {
        var widest = Math.Max(
            title.Max(line => text.MeasureWidth(line, AnalysisTextStyle.Title)),
            body.Select(line => text.MeasureWidth(line, AnalysisTextStyle.Body)).DefaultIfEmpty(0).Max());
        var inset = body.Count == 0 ? RectangleTextInset : NoteTextInset;
        var width = Math.Ceiling(Math.Clamp(widest + inset + MeasureSlack, MinimumWidth, MaximumWidth) / 10) * 10;
        var textWidth = width - inset;

        var titleHeight = text.MeasureHeight(string.Join('\n', title), AnalysisTextStyle.Title, textWidth);
        var height = body.Count == 0
            ? Math.Max(MinimumHeight, titleHeight + RectangleVerticalPadding)
            : 2 * NotePadding + titleHeight + NoteSeparatorSpacing +
              text.MeasureHeight(string.Join('\n', body), AnalysisTextStyle.Body, textWidth);

        return (width, Math.Ceiling(height / 10) * 10);
    }

    // ----- Identifiants -----

    private static string RelativeKey(string solutionDirectory, string path) =>
        Path.GetRelativePath(solutionDirectory, path).Replace('\\', '/').ToLowerInvariant();

    /// <summary>Identifiant stable : empreinte de la clé.</summary>
    private static Guid DeriveId(string key) => new(MD5.HashData(Encoding.UTF8.GetBytes(key)));
}
