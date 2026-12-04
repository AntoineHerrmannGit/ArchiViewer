namespace Models.Shapes;

public sealed class DiagramDocument
{
    public int Version { get; set; } = 1;
    public string Title { get; set; } = "Diagramme sans titre";
    public List<DiagramNode> Nodes { get; set; } = [];
    public List<DiagramEdge> Edges { get; set; } = [];
}
