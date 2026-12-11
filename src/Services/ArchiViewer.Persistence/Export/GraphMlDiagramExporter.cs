using System.Text;
using System.Xml;
using System.Xml.Linq;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Interchange;

namespace ArchiViewer.Persistence.Export;

/// <summary>
/// Export GraphML : le graphe (formes, liens) lisible par yEd, Gephi ou NetworkX, et toutes les propriétés
/// d’ArchiViewer dans des clés &lt;data&gt;, si bien que l’import redonne exactement le même diagramme.
/// Une valeur nulle n’est pas écrite.
/// </summary>
public sealed class GraphMlDiagramExporter : IDiagramExporter
{
    public string Id => "graphml";
    public string FormatName => "GraphML";
    public string FileFilter => GraphMlFormat.FileFilter;
    public string DefaultExtension => ".graphml";
    public int Order => 20;

    public string Export(DiagramDocument document)
    {
        var ns = GraphMlFormat.Namespace;
        var root = new XElement(ns + "graphml");
        AddKeys(root, "d", "graph", InterchangeProperties.Document);
        AddKeys(root, "n", "node", InterchangeProperties.Node);
        AddKeys(root, "e", "edge", InterchangeProperties.Edge);

        var graph = new XElement(ns + "graph", new XAttribute("id", "G"), new XAttribute("edgedefault", "directed"));
        AddData(graph, "d", InterchangeProperties.Document, document);
        foreach (var node in document.Nodes)
        {
            var element = new XElement(ns + "node", new XAttribute("id", node.Id));
            AddData(element, "n", InterchangeProperties.Node, node);
            graph.Add(element);
        }
        foreach (var edge in document.Edges)
        {
            var element = new XElement(ns + "edge",
                new XAttribute("id", edge.Id), new XAttribute("source", edge.SourceId), new XAttribute("target", edge.TargetId));
            AddData(element, "e", InterchangeProperties.Edge, edge);
            graph.Add(element);
        }
        root.Add(graph);

        var builder = new StringBuilder();
        using (var writer = XmlWriter.Create(builder, new XmlWriterSettings { Indent = true, Encoding = Encoding.UTF8 }))
            new XDocument(new XDeclaration("1.0", "utf-8", null), root).Save(writer);
        return builder.ToString().Replace("encoding=\"utf-16\"", "encoding=\"utf-8\"", StringComparison.Ordinal);
    }

    private static void AddKeys(XElement root, string domain, string target, IReadOnlyList<InterchangeProperty> properties)
    {
        foreach (var property in properties)
        {
            root.Add(new XElement(GraphMlFormat.Namespace + "key",
                new XAttribute("id", GraphMlFormat.KeyId(domain, property.Name)),
                new XAttribute("for", target),
                new XAttribute("attr.name", GraphMlFormat.AttributeName(domain, property)),
                new XAttribute("attr.type", GraphMlFormat.AttributeType(property.Type))));
        }
    }

    private static void AddData(XElement element, string domain, IReadOnlyList<InterchangeProperty> properties, object source)
    {
        foreach (var property in properties)
        {
            var value = property.Get(source);
            if (value is null)
                continue;
            element.Add(new XElement(GraphMlFormat.Namespace + "data",
                new XAttribute("key", GraphMlFormat.KeyId(domain, property.Name)), InterchangeText.Format(value)));
        }
    }
}
