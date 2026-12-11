using System.Text;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Interchange;

namespace ArchiViewer.Persistence.Export;

/// <summary>
/// Export CSV pour un tableur : une ligne pour le diagramme, une par forme, une par lien, séparateur « ; », UTF-8 avec
/// BOM (Excel en français l’ouvre directement). Toutes les propriétés sont écrites, sauf les images.
/// </summary>
public sealed class CsvDiagramExporter : IDiagramExporter
{
    public string Id => "csv";
    public string FormatName => "CSV";
    public string FileFilter => CsvFormat.FileFilter;
    public string DefaultExtension => ".csv";
    public int Order => 30;

    public string Export(DiagramDocument document)
    {
        var nodeProperties = InterchangeProperties.Node.Where(property => property.Name != CsvFormat.ExcludedProperty).ToArray();
        var columns = new List<string> { CsvFormat.TypeColumn, CsvFormat.IdColumn };
        columns.AddRange(InterchangeProperties.Document.Select(property => property.Name));
        columns.AddRange(nodeProperties.Select(property => property.Name));
        columns.Add(CsvFormat.SourceColumn);
        columns.Add(CsvFormat.TargetColumn);
        columns.AddRange(InterchangeProperties.Edge.Select(property => property.Name));
        columns = columns.Distinct().ToList();
        var index = columns.Select((name, position) => (name, position)).ToDictionary(pair => pair.name, pair => pair.position);

        var builder = new StringBuilder("﻿");
        WriteRow(builder, columns);

        var row = NewRow(columns.Count, CsvFormat.DocumentType, string.Empty);
        Fill(row, index, InterchangeProperties.Document, document);
        WriteRow(builder, row);

        foreach (var node in document.Nodes)
        {
            row = NewRow(columns.Count, CsvFormat.NodeType, node.Id.ToString());
            Fill(row, index, nodeProperties, node);
            WriteRow(builder, row);
        }
        foreach (var edge in document.Edges)
        {
            row = NewRow(columns.Count, CsvFormat.EdgeType, edge.Id.ToString());
            row[index[CsvFormat.SourceColumn]] = edge.SourceId.ToString();
            row[index[CsvFormat.TargetColumn]] = edge.TargetId.ToString();
            Fill(row, index, InterchangeProperties.Edge, edge);
            WriteRow(builder, row);
        }
        return builder.ToString();
    }

    private static string[] NewRow(int count, string type, string id)
    {
        var row = Enumerable.Repeat(string.Empty, count).ToArray();
        row[0] = type;
        row[1] = id;
        return row;
    }

    private static void Fill(string[] row, Dictionary<string, int> index, IEnumerable<InterchangeProperty> properties, object source)
    {
        foreach (var property in properties)
            row[index[property.Name]] = InterchangeText.Format(property.Get(source));
    }

    private static void WriteRow(StringBuilder builder, IEnumerable<string> values) =>
        builder.Append(string.Join(CsvFormat.Separator, values.Select(value => CsvText.Escape(value, CsvFormat.Separator)))).Append("\r\n");
}
