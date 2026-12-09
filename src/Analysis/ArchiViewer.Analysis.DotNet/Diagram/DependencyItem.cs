using ArchiViewer.Analysis.DotNet.Model;
using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Analysis.DotNet.Diagram;

/// <summary>Projet du diagramme en construction : ses paquets affichés, ses dépendances et sa forme.</summary>
internal sealed class DependencyItem(string key, ProjectModel project, IReadOnlyList<PackageReferenceModel> packages)
{
    public string Key { get; } = key;
    public string Name => Project.Name;
    public ProjectModel Project { get; } = project;

    /// <summary>Paquets déclarés par le projet et affichés dans sa forme, triés par identifiant.</summary>
    public IReadOnlyList<PackageReferenceModel> Packages { get; } = packages;

    public List<DependencyItem> Dependencies { get; } = [];
    public List<DependencyItem> Dependents { get; } = [];
    public DiagramNode? Node { get; set; }
}
