using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Presentation;

public sealed class SelectAllTests : IDisposable
{
    private readonly PresentationFixture _fixture = new();

    [Fact]
    public void SelectionneToutesLesFormesEtLesGroupes()
    {
        var group = Guid.NewGuid();
        var nodes = new[]
        {
            PresentationFixture.Node(100, 100),
            PresentationFixture.Node(400, 100, group),
            PresentationFixture.Node(700, 100, group)
        };
        _fixture.Load(nodes, [PresentationFixture.Edge(nodes[0], nodes[1])]);
        _fixture.Diagram.SelectNode(nodes[0].Id);

        Assert.True(_fixture.Shell.SelectAllCommand.CanExecute(null));
        _fixture.Shell.SelectAllCommand.Execute(null);

        Assert.Equal(nodes.Select(node => node.Id).ToHashSet(), _fixture.Diagram.Selection.NodeIds.ToHashSet());
        Assert.Equal(nodes[0].Id, _fixture.Diagram.Selection.PrimaryNodeId);
        Assert.Equal("3 formes sélectionnées", _fixture.Status);
    }

    [Fact]
    public void UneSeuleForme_MessageAuSingulier()
    {
        _fixture.Load([PresentationFixture.Node()]);
        _fixture.Diagram.SelectAll();
        Assert.Equal("1 forme sélectionnée", _fixture.Status);
    }

    [Fact]
    public void DiagrammeVideOuAccueil_Indisponible()
    {
        Assert.True(_fixture.Shell.IsStartPageActive);
        Assert.False(_fixture.Shell.SelectAllCommand.CanExecute(null));

        _fixture.Load([]);
        Assert.False(_fixture.Diagram.CanSelectAll);
        _fixture.Diagram.SelectAll();
        Assert.True(_fixture.Diagram.Selection.IsEmpty);
    }

    public void Dispose() => _fixture.Dispose();
}
