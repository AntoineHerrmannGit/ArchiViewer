using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout;
using Microsoft.Extensions.DependencyInjection;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Layout;

public sealed class LayoutTests
{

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
        var catalog = new LayoutEngineCatalog([new FakeLayoutEngine("a"), new FakeLayoutEngine("b")]);
        Assert.Equal("a", catalog.Default?.Id);
        Assert.Throws<ArgumentException>(() => new LayoutEngineCatalog([new FakeLayoutEngine("a"), new FakeLayoutEngine("A")]));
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
