namespace ArchiViewer.Domain.Diagrams;

/// <summary>Document de diagramme : formes et liens. L’ordre des propriétés fixe l’ordre du JSON.</summary>
public sealed class DiagramDocument
{
    /// <summary>
    /// Seule version de format prise en charge à l’écriture. Les fichiers de version 1 sont convertis à l’ouverture
    /// (version 2 : forme « Note », avec <see cref="DiagramNode.Body"/> et <see cref="DiagramNode.ShowBodySeparator"/>).
    /// </summary>
    public const int CurrentVersion = 2;

    /// <summary>Titre d’un document qui n’a jamais été nommé.</summary>
    public const string UntitledTitle = "Diagramme sans titre";

    public int Version { get; set; } = CurrentVersion;
    public string Title { get; set; } = UntitledTitle;
    public List<DiagramNode> Nodes { get; set; } = [];
    public List<DiagramEdge> Edges { get; set; } = [];

    /// <summary>Copie profonde. Les données d’image sont partagées : elles ne sont jamais modifiées en place.</summary>
    public DiagramDocument Clone() => new()
    {
        Version = Version,
        Title = Title,
        Nodes = Nodes.Select(node => node.Clone()).ToList(),
        Edges = Edges.Select(edge => edge.Clone()).ToList()
    };
}
