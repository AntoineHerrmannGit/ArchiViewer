namespace ArchiViewer.Domain.Diagrams;

/// <summary>
/// Document de diagramme : formes et liens. L’ordre des propriétés fixe l’ordre du JSON. Il n’existe qu’un seul
/// format de fichier, sans numéro de version ni conversion d’anciens formats.
/// </summary>
public sealed class DiagramDocument
{
    /// <summary>Titre d’un document qui n’a jamais été nommé.</summary>
    public const string UntitledTitle = "Diagramme sans titre";

    public string Title { get; set; } = UntitledTitle;

    /// <summary>Nature du diagramme : dessin libre ou dépendances entre projets.</summary>
    public DiagramKind Kind { get; set; } = DiagramKind.Drawing;
    public List<DiagramNode> Nodes { get; set; } = [];
    public List<DiagramEdge> Edges { get; set; } = [];

    /// <summary>Copie profonde. Les données d’image sont partagées : elles ne sont jamais modifiées en place.</summary>
    public DiagramDocument Clone() => new()
    {
        Title = Title,
        Kind = Kind,
        Nodes = Nodes.Select(node => node.Clone()).ToList(),
        Edges = Edges.Select(edge => edge.Clone()).ToList()
    };
}
