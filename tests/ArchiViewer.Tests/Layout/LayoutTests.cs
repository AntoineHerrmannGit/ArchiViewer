using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Layout;

public sealed class LayoutTests
{
    private sealed class FakeEngine(string id) : ILayoutEngine
    {
        public string Id => id;
        public string DisplayName => id;
        public LayoutResult Compute(DiagramDocument document, CancellationToken cancellationToken = default) =>
            new(document.Nodes.ToDictionary(node => node.Id, _ => new Point2D(0, 0)));
    }

    [Fact]
    public void Catalogue_VideParDefaut()
    {
        var catalog = new ServiceCollection().AddArchiViewerLayout().BuildServiceProvider().GetRequiredService<ILayoutEngineCatalog>();
        Assert.Empty(catalog.Engines);
        Assert.Null(catalog.Default);
    }

    [Fact]
    public void Catalogue_LePremierMoteurEnregistreEstLeMoteurParDefaut()
    {
        var catalog = new LayoutEngineCatalog([new FakeEngine("a"), new FakeEngine("b")]);
        Assert.Equal("a", catalog.Default?.Id);
        Assert.Throws<ArgumentException>(() => new LayoutEngineCatalog([new FakeEngine("a"), new FakeEngine("A")]));
    }

    [Fact]
    public void Resultat_ValideContreLeDocument()
    {
        var node = new DiagramNode();
        var document = new DiagramDocument { Nodes = [node] };
        new LayoutResult(new Dictionary<Guid, Point2D> { [node.Id] = new(1, 2) }).EnsureValidFor(document);
        Assert.Throws<LayoutException>(() => new LayoutResult(new Dictionary<Guid, Point2D> { [Guid.NewGuid()] = new(1, 2) }).EnsureValidFor(document));
        Assert.Throws<LayoutException>(() => new LayoutResult(new Dictionary<Guid, Point2D> { [node.Id] = new(double.NaN, 2) }).EnsureValidFor(document));
        Assert.Throws<LayoutException>(() => new LayoutResult(new Dictionary<Guid, Point2D> { [node.Id] = new(-1, 2) }).EnsureValidFor(document));
    }
}
