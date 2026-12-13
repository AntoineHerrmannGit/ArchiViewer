using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Persistence.Import.Dot;
using ArchiViewer.Persistence.Interchange;

namespace ArchiViewer.Persistence.Import;

/// <summary>
/// Import Graphviz DOT. Sont repris : les nœuds (label, shape, couleurs, style, penwidth, width, height, pos), les
/// arêtes (label, dir, color, style), le titre du graphe (label) et les sous-graphes « cluster », qui deviennent des
/// groupes. Les couleurs sont ramenées à la palette. Sans « pos », les nœuds sont posés en grille.
/// </summary>
public sealed partial class DotDiagramImporter : IDiagramImporter
{
    /// <summary>Points DOT (1/72 de pouce) par pixel (1/96 de pouce).</summary>
    private const double PointsPerPixel = 0.75;

    /// <summary>Pixels par pouce (width et height sont en pouces).</summary>
    private const double PixelsPerInch = 96;

    public string Id => "dot";
    public string FormatName => "DOT";
    public string FileFilter => "Graphviz DOT (*.dot;*.gv)|*.dot;*.gv";
    public int Order => 10;

    public DiagramImport Import(string text)
    {
        var graph = DotReader.Read(text);
        var document = new DiagramDocument();
        if (Attribute(graph.Attributes, "label") is { Length: > 0 } title)
            document.Title = Label(title, string.Empty, graph.Name);

        var ids = new Dictionary<string, DiagramNode>(StringComparer.Ordinal);
        var unplaced = new HashSet<Guid>();
        var groups = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var dotNode in graph.Nodes)
        {
            var node = CreateNode(dotNode, graph.Name, out var placed);
            if (!placed)
                unplaced.Add(node.Id);
            if (dotNode.Cluster is { } cluster)
            {
                if (!groups.TryGetValue(cluster, out var groupId))
                    groups[cluster] = groupId = Guid.NewGuid();
                node.GroupId = groupId;
            }
            ids[dotNode.Id] = node;
            document.Nodes.Add(node);
        }

        // Un groupe compte au moins deux formes.
        foreach (var single in document.Nodes.GroupBy(node => node.GroupId).Where(group => group.Key is not null && group.Count() < 2))
            foreach (var node in single)
                node.GroupId = null;

        foreach (var dotEdge in graph.Edges)
            document.Edges.Add(CreateEdge(dotEdge, graph.Directed, ids));

        return new DiagramImport(document, ImportPlacement.Place(document, unplaced));
    }

    private static DiagramNode CreateNode(DotNode dotNode, string? graphName, out bool placed)
    {
        var attributes = dotNode.Attributes;
        var shapeName = Attribute(attributes, "shape")?.ToLowerInvariant() ?? "ellipse";
        var label = attributes.TryGetValue("label", out var labelToken) ? labelToken : null;
        var node = new DiagramNode { Shape = Shape(shapeName, label) };

        var text = label is null ? dotNode.Id
            : label.Kind == DotTokenKind.Html ? HtmlText(label.Text)
            : label.Text;
        if (shapeName is "record" or "mrecord" && label?.Kind != DotTokenKind.Html && RecordFields(text) is { Count: >= 1 } fields)
        {
            node.Title = Label(fields[0], dotNode.Id, graphName);
            if (fields.Count > 1)
            {
                node.Shape = DiagramShapeKind.Note;
                node.Body = string.Join('\n', fields.Skip(1).Select(field => Label(field, dotNode.Id, graphName)));
            }
        }
        else
        {
            node.Title = label?.Kind == DotTokenKind.Html ? text : Label(text, dotNode.Id, graphName);
        }

        var style = Attribute(attributes, "style")?.ToLowerInvariant() ?? string.Empty;
        var color = ColorMatcher.Match(Attribute(attributes, "color"));
        var fill = ColorMatcher.Match(Attribute(attributes, "fillcolor")) ?? (style.Contains("filled") ? color : null);
        if (node.IsText)
        {
            node.BorderStyle = LineStyle.Transparent;
            node.BorderColor = ColorEnum.Transparent;
        }
        else
        {
            if (fill is { } fillColor)
                node.FillColor = fillColor;
            if (color is { } borderColor)
                node.BorderColor = borderColor;
            node.BorderStyle = LineStyleOf(style) ?? node.BorderStyle;
            if (Number(attributes, "penwidth") is { } penWidth)
                node.BorderThickness = Math.Clamp((int)Math.Round(penWidth), 1, 8);
            node.Filling = style.Contains("striped") ? FillingStyle.Striped : FillingStyle.Solid;
        }
        if (ColorMatcher.Match(Attribute(attributes, "fontcolor")) is { } fontColor && fontColor != ColorEnum.Transparent)
            node.TextColor = fontColor;

        if (Number(attributes, "width") is { } width && width > 0)
            node.Width = Math.Max(20, Math.Round(width * PixelsPerInch));
        if (Number(attributes, "height") is { } height && height > 0)
            node.Height = Math.Max(20, Math.Round(height * PixelsPerInch));

        placed = false;
        if (Attribute(attributes, "pos") is { } pos && Point(pos) is { } center)
        {
            // DOT : centre du nœud, en points, axe vertical vers le haut.
            node.X = center.X / PointsPerPixel - node.Width / 2;
            node.Y = -center.Y / PointsPerPixel - node.Height / 2;
            placed = true;
        }
        return node;
    }

    private static DiagramEdge CreateEdge(DotEdge dotEdge, bool directed, Dictionary<string, DiagramNode> ids)
    {
        var attributes = dotEdge.Attributes;
        var dir = Attribute(attributes, "dir")?.ToLowerInvariant() ?? (directed ? "forward" : "none");
        var (from, to) = dir == "back" ? (dotEdge.To, dotEdge.From) : (dotEdge.From, dotEdge.To);
        var edge = new DiagramEdge
        {
            SourceId = ids[from].Id,
            TargetId = ids[to].Id,
            Direction = dir switch
            {
                "both" => EdgeDirection.Both,
                "none" => EdgeDirection.None,
                _ => EdgeDirection.Forward
            }
        };
        if (attributes.TryGetValue("label", out var label))
            edge.Label = label.Kind == DotTokenKind.Html ? HtmlText(label.Text) : Label(label.Text, string.Empty, null);
        if (ColorMatcher.Match(Attribute(attributes, "color")?.Split(':')[0]) is { } color)
            edge.StrokeColor = color;
        edge.StrokeStyle = LineStyleOf(Attribute(attributes, "style")?.ToLowerInvariant() ?? string.Empty) ?? LineStyle.Solid;
        if (Attribute(attributes, "archiviewer_routing") is { } routing &&
            Enum.TryParse<EdgeRouting>(routing, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed))
            edge.Routing = parsed;
        return edge;
    }

    private static DiagramShapeKind Shape(string shape, DotToken? label) => shape switch
    {
        "ellipse" or "oval" or "circle" or "doublecircle" or "egg" or "point" => DiagramShapeKind.Ellipse,
        "diamond" or "mdiamond" => DiagramShapeKind.Diamond,
        "plaintext" or "plain" or "none" or "underline" => DiagramShapeKind.Text,
        "note" => DiagramShapeKind.Note,
        "triangle" or "invtriangle" => DiagramShapeKind.Triangle,
        "hexagon" => DiagramShapeKind.Hexagon,
        "octagon" or "doubleoctagon" or "tripleoctagon" => DiagramShapeKind.Octagon,
        "parallelogram" => DiagramShapeKind.Parallelogram,
        "cylinder" => DiagramShapeKind.Cylinder,
        "tab" or "folder" => DiagramShapeKind.Document,
        _ => DiagramShapeKind.Rectangle
    };

    private static LineStyle? LineStyleOf(string style) =>
        style.Contains("invis") ? LineStyle.Transparent
        : style.Contains("dashed") ? LineStyle.Dashed
        : style.Contains("dotted") ? LineStyle.Dotted
        : null;

    private static string? Attribute(Dictionary<string, DotToken> attributes, string name) =>
        attributes.TryGetValue(name, out var token) ? token.Text : null;

    private static double? Number(Dictionary<string, DotToken> attributes, string name) =>
        Attribute(attributes, name) is { } text && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) &&
        double.IsFinite(value)
            ? value
            : null;

    /// <summary>« x,y » ou « x,y! » (position fixée) ; null si illisible.</summary>
    private static (double X, double Y)? Point(string text)
    {
        var parts = text.TrimEnd('!').Split(',');
        return parts.Length >= 2 &&
               double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
               double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y) &&
               double.IsFinite(x) && double.IsFinite(y)
            ? (x, y)
            : null;
    }

    /// <summary>
    /// Libellé DOT en texte : \n, \l et \r deviennent des sauts de ligne, \N le nom du nœud, \G celui du graphe ; les
    /// autres caractères protégés (\\, \{, \|…) sont rendus tels quels.
    /// </summary>
    private static string Label(string text, string nodeId, string? graphName)
    {
        var builder = new StringBuilder(text.Length);
        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] != '\\' || index + 1 >= text.Length)
            {
                builder.Append(text[index]);
                continue;
            }
            var next = text[++index];
            switch (next)
            {
                case 'n' or 'l' or 'r':
                    builder.Append('\n');
                    break;
                case 'N':
                    builder.Append(nodeId);
                    break;
                case 'G':
                    builder.Append(graphName ?? string.Empty);
                    break;
                default:
                    builder.Append(next);
                    break;
            }
        }
        return builder.ToString().TrimEnd('\n');
    }

    /// <summary>Champs d’un enregistrement « {a|b|c} » ou « a|b » (séparateurs protégés par \ ignorés, ports retirés).</summary>
    private static List<string> RecordFields(string label)
    {
        var text = label.Trim();
        if (text.StartsWith('{') && text.EndsWith('}') && !text.EndsWith("\\}", StringComparison.Ordinal))
            text = text[1..^1];
        var fields = new List<string>();
        var field = new StringBuilder();
        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] == '\\' && index + 1 < text.Length)
            {
                field.Append(text[index]).Append(text[++index]);
                continue;
            }
            if (text[index] == '|')
            {
                fields.Add(field.ToString().Trim());
                field.Clear();
                continue;
            }
            if (text[index] is '{' or '}')
                continue;
            field.Append(text[index]);
        }
        fields.Add(field.ToString().Trim());
        return fields.Select(value => PortPattern().Replace(value, string.Empty)).ToList();
    }

    /// <summary>Texte d’un libellé HTML : balises retirées, &lt;br/&gt; en saut de ligne, entités courantes traduites.</summary>
    private static string HtmlText(string html)
    {
        var text = BreakPattern().Replace(html, "\n");
        text = TagPattern().Replace(text, string.Empty);
        return System.Net.WebUtility.HtmlDecode(text).Trim();
    }

    [GeneratedRegex(@"^<[^>]*>\s*")]
    private static partial Regex PortPattern();

    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex BreakPattern();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex TagPattern();
}
