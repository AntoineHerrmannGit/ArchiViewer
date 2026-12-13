using System.Globalization;
using System.Text;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Persistence.Export;

/// <summary>Export Graphviz DOT : positions fixes (neato), styles et couleurs des formes et des liens.</summary>
public sealed class DotDiagramExporter : IDiagramExporter
{
    public string Id => "dot";
    public string FormatName => "DOT";
    public string FileFilter => "Graphviz DOT (*.dot)|*.dot";
    public string DefaultExtension => ".dot";
    public int Order => 10;

    public string Export(DiagramDocument document)
    {
        var builder = new StringBuilder();
        builder.AppendLine("digraph ArchiViewer {");
        builder.AppendLine("  graph [layout=neato, bgcolor=\"transparent\", overlap=false, splines=true];");
        builder.AppendLine("  node [style=\"filled\", fontname=\"Segoe UI\", fontsize=11, penwidth=2, margin=\"0.16,0.10\"];");
        builder.AppendLine("  edge [fontname=\"Segoe UI\", fontsize=9, color=\"#64748B\", arrowsize=0.8];");

        foreach (var node in document.Nodes)
        {
            var isTextNode = node.Shape is DiagramShapeKind.Text or DiagramShapeKind.Icon;
            var shape = node.Shape switch
            {
                DiagramShapeKind.Ellipse => "ellipse",
                DiagramShapeKind.Diamond => "diamond",
                DiagramShapeKind.Text or DiagramShapeKind.Icon => "plaintext",
                DiagramShapeKind.Note when node.ShowBodySeparator => "record",
                DiagramShapeKind.Triangle => "triangle",
                DiagramShapeKind.Hexagon => "hexagon",
                DiagramShapeKind.Octagon => "octagon",
                DiagramShapeKind.Parallelogram => "parallelogram",
                DiagramShapeKind.Cylinder => "cylinder",
                DiagramShapeKind.Document => "tab",
                DiagramShapeKind.Cloud => "ellipse",
                _ => "box"
            };
            var isTransparentFill = node.FillColor == ColorEnum.Transparent;
            var fill = isTextNode || isTransparentFill ? "transparent" : node.FillColor.ToHex();
            var border = isTextNode || node.BorderStyle == LineStyle.Transparent
                ? "transparent"
                : node.BorderColor.ToHex();
            var fontColor = (node.TextColor ?? ColorEnum.Graphite500).ToHex();
            var fillStyle = node.Filling switch
            {
                FillingStyle.Striped => "striped",
                _ => "filled"
            };
            var nodeStyles = new List<string>();
            if (!isTextNode)
            {
                nodeStyles.Add(fillStyle);
                var borderStyle = GetDotLineStyle(node.BorderStyle);
                if (borderStyle is not null)
                    nodeStyles.Add(borderStyle);
            }
            builder.Append("  \"").Append(node.Id).Append("\" [label=\"")
                .Append(Label(node)).Append("\", shape=").Append(shape)
                .Append(", fillcolor=\"").Append(fill).Append("\", color=\"").Append(border)
                .Append("\", fontcolor=\"").Append(fontColor)
                .Append("\", penwidth=").Append(Math.Max(1, node.BorderThickness));
            if (nodeStyles.Count > 0)
                builder.Append(", style=\"").Append(string.Join(",", nodeStyles)).Append("\"");
            builder.Append(", fixedsize=true, width=").Append((node.Width / 96d).ToString("0.##", CultureInfo.InvariantCulture))
                .Append(", height=").Append((node.Height / 96d).ToString("0.##", CultureInfo.InvariantCulture))
                .Append(", pos=\"").Append(((node.X + node.Width / 2) * 0.75).ToString("0.##", CultureInfo.InvariantCulture))
                .Append(",-").Append(((node.Y + node.Height / 2) * 0.75).ToString("0.##", CultureInfo.InvariantCulture)).Append("!\"")
                .AppendLine("];");
        }

        foreach (var edge in document.Edges)
        {
            if (!document.Nodes.Any(node => node.Id == edge.SourceId) || !document.Nodes.Any(node => node.Id == edge.TargetId))
                continue;

            var color = edge.StrokeStyle == LineStyle.Transparent ? "transparent" : edge.StrokeColor.ToHex();
            builder.Append("  \"").Append(edge.SourceId).Append("\" -> \"")
                .Append(edge.TargetId).Append("\"");
            builder.Append(" [dir=").Append(edge.Direction switch
            {
                EdgeDirection.None => "none",
                EdgeDirection.Both => "both",
                _ => "forward"
            })
            .Append(", color=\"").Append(color).Append("\"")
            .Append(", archiviewer_routing=\"").Append(edge.Routing.ToString().ToLowerInvariant()).Append("\"");
            var lineStyle = GetDotLineStyle(edge.StrokeStyle);
            if (lineStyle is not null)
                builder.Append(", style=\"").Append(lineStyle).Append("\"");
            if (!string.IsNullOrWhiteSpace(edge.Label))
                builder.Append(", label=\"").Append(Escape(edge.Label)).Append("\"");
            builder.AppendLine("];");
        }

        builder.AppendLine("}");
        return builder.ToString();
    }

    private static string? GetDotLineStyle(LineStyle lineStyle) => lineStyle switch
    {
        LineStyle.ShortDashed or LineStyle.Dashed or LineStyle.LongDashed => "dashed",
        LineStyle.Dotted => "dotted",
        _ => null
    };

    /// <summary>
    /// Texte du nœud. Une note séparée devient un enregistrement DOT « {titre|texte} » (titre au-dessus du texte,
    /// séparés par un trait) ; sans séparation, le texte suit le titre après une ligne vide.
    /// </summary>
    private static string Label(DiagramNode node)
    {
        if (!node.IsNote)
            return Escape(node.Title);
        if (!node.ShowBodySeparator)
            return Escape(node.Body.Length == 0 ? node.Title : node.Title + "\n\n" + node.Body);
        return "{" + EscapeRecord(node.Title) + "|" + EscapeRecord(node.Body) + "}";
    }

    /// <summary>Champ d’enregistrement DOT : les caractères de structure { } | &lt; &gt; sont protégés.</summary>
    private static string EscapeRecord(string value)
    {
        var escaped = Escape(value);
        foreach (var special in new[] { "{", "}", "|", "<", ">" })
            escaped = escaped.Replace(special, "\\" + special, StringComparison.Ordinal);
        return escaped;
    }

    private static string Escape(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal)
            .Replace("\r", string.Empty, StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal);
}
