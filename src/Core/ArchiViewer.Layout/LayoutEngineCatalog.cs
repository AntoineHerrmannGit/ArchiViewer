using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Layout;

/// <summary>Catalogue alimenté par les moteurs enregistrés ; le premier enregistré est le moteur par défaut.</summary>
public sealed class LayoutEngineCatalog : ILayoutEngineCatalog
{
    public LayoutEngineCatalog(IEnumerable<ILayoutEngine> engines)
    {
        Engines = engines.ToArray();
        var duplicate = Engines.GroupBy(engine => engine.Id, StringComparer.OrdinalIgnoreCase).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
            throw new ArgumentException($"Plusieurs moteurs de mise en page portent l’identifiant « {duplicate.Key} ».", nameof(engines));
    }

    public IReadOnlyList<ILayoutEngine> Engines { get; }

    public ILayoutEngine? Default => Engines.Count > 0 ? Engines[0] : null;

    public ILayoutEngine? RecommendedFor(DiagramKind kind) =>
        Engines.FirstOrDefault(engine => engine.IsRecommendedFor(kind)) ?? Default;
}
