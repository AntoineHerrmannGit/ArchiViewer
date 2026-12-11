using System.Xml;
using System.Xml.Linq;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Interchange;

namespace ArchiViewer.Persistence.Import;

/// <summary>
/// Import GraphML : les fichiers exportés par ArchiViewer redonnent exactement le diagramme ; ceux d’autres logiciels
/// donnent leurs nœuds et leurs arêtes. Les clés sont reconnues par leur nom (« label », « x », « fillColor »…), sans
/// tenir compte de la casse ; les clés inconnues sont ignorées. Les nœuds sans position sont posés en grille.
/// </summary>
public sealed class GraphMlDiagramImporter : IDiagramImporter
{
    public string Id => "graphml";
    public string FormatName => "GraphML";
    public string FileFilter => GraphMlFormat.FileFilter;
    public int Order => 20;

    public DiagramImport Import(string text)
    {
        XDocument xml;
        try
        {
            xml = XDocument.Parse(text);
        }
        catch (XmlException exception)
        {
            throw new InvalidDataException($"XML illisible : {exception.Message}", exception);
        }

        var root = xml.Root;
        if (root is null || root.Name.LocalName != "graphml")
            throw new InvalidDataException("ce n’est pas un fichier GraphML (élément racine « graphml » attendu).");
        var graph = root.Elements().FirstOrDefault(element => element.Name.LocalName == "graph")
                    ?? throw new InvalidDataException("le fichier ne contient aucun graphe.");

        var keys = root.Elements().Where(element => element.Name.LocalName == "key")
            .Select(element => (Id: (string?)element.Attribute("id"), For: (string?)element.Attribute("for") ?? "all",
                Name: (string?)element.Attribute("attr.name")))
            .Where(key => key.Id is not null && key.Name is not null)
            .GroupBy(key => key.Id!)
            .ToDictionary(group => group.Key, group => group.First());

        var directed = !string.Equals((string?)graph.Attribute("edgedefault"), "undirected", StringComparison.OrdinalIgnoreCase);
        var document = new DiagramDocument();
        Apply(document, "graph", graph, keys, InterchangeProperties.Document, "d");

        var ids = new ForeignIds();
        var unplaced = new HashSet<Guid>();
        foreach (var element in Children(graph, "node"))
        {
            var id = (string?)element.Attribute("id") ?? throw new InvalidDataException("un nœud n’a pas d’identifiant.");
            if (ids.Contains(id))
                throw new InvalidDataException($"le nœud « {id} » est déclaré deux fois.");
            var node = new DiagramNode { Id = ids.Get(id), Title = id };
            var found = Apply(node, "node", element, keys, InterchangeProperties.Node, "n");
            if (!found.Contains("x") || !found.Contains("y"))
                unplaced.Add(node.Id);
            document.Nodes.Add(node);
        }

        foreach (var element in Children(graph, "edge"))
        {
            var source = (string?)element.Attribute("source");
            var target = (string?)element.Attribute("target");
            if (source is null || target is null || !ids.Contains(source) || !ids.Contains(target))
                throw new InvalidDataException($"l’arête de « {source} » vers « {target} » relie un nœud inconnu.");
            var edge = new DiagramEdge
            {
                Id = (string?)element.Attribute("id") is { } edgeId && Guid.TryParse(edgeId, out var guid) ? guid : Guid.NewGuid(),
                SourceId = ids.Get(source),
                TargetId = ids.Get(target),
                Direction = IsDirected(element, directed) ? EdgeDirection.Forward : EdgeDirection.None
            };
            Apply(edge, "edge", element, keys, InterchangeProperties.Edge, "e");
            document.Edges.Add(edge);
        }

        return new DiagramImport(document, ImportPlacement.Place(document, unplaced));
    }

    private static IEnumerable<XElement> Children(XElement graph, string name) =>
        graph.Elements().Where(element => element.Name.LocalName == name);

    private static bool IsDirected(XElement edge, bool graphDefault) =>
        (string?)edge.Attribute("directed") is { } value ? bool.TryParse(value, out var directed) && directed : graphDefault;

    /// <summary>Applique les &lt;data&gt; reconnus ; renvoie les noms d’échange trouvés.</summary>
    private static HashSet<string> Apply(object target, string kind, XElement element,
        Dictionary<string, (string? Id, string For, string? Name)> keys, IReadOnlyList<InterchangeProperty> properties, string domain)
    {
        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var data in element.Elements().Where(child => child.Name.LocalName == "data"))
        {
            if ((string?)data.Attribute("key") is not { } keyId || !keys.TryGetValue(keyId, out var key) ||
                key.For != "all" && key.For != kind)
                continue;

            var property = properties.FirstOrDefault(candidate =>
                string.Equals(GraphMlFormat.AttributeName(domain, candidate), key.Name, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(candidate.Name, key.Name, StringComparison.OrdinalIgnoreCase));
            if (property is null)
                continue;

            try
            {
                property.Set(target, InterchangeText.Parse(data.Value, property.Type));
            }
            catch (Exception exception) when (exception is FormatException or OverflowException or NotSupportedException)
            {
                throw new InvalidDataException($"valeur « {data.Value} » illisible pour « {key.Name} » : {exception.Message}.", exception);
            }
            found.Add(property.Name);
        }
        return found;
    }
}
