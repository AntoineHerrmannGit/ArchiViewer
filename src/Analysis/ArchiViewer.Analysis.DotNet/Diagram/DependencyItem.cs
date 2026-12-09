using ArchiViewer.Analysis.DotNet.Model;
using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Analysis.DotNet.Diagram;

/// <summary>Élément du diagramme en construction : un projet ou un paquet, avec sa couche, sa forme et ses liens.</summary>
internal sealed class DependencyItem(string key, string name, ProjectModel? project)
{
    public string Key { get; } = key;
    public string Name { get; } = name;
    public ProjectModel? Project { get; } = project;
    public bool IsProject => Project is not null;
    public HashSet<string?> Versions { get; } = [];
    public List<DependencyItem> Dependencies { get; } = [];
    public List<DependencyItem> Dependents { get; } = [];
    public DiagramNode? Node { get; set; }
}
