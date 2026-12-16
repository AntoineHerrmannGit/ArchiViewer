using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Presentation;

public sealed class ToolboxSectionsTests : IDisposable
{
    private readonly PresentationFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Fact]
    public void MenuFormesOuvertAuDepart() =>
        Assert.True(_fixture.Shell.Toolbox.Sections.AreShapesOpen);

    [Fact]
    public void EtatPartageParTousLesOnglets()
    {
        _fixture.Shell.Toolbox.Sections.AreShapesOpen = false;
        _fixture.Shell.NewCommand.Execute(null);

        Assert.Equal(2, _fixture.Shell.Documents.Count);
        Assert.NotSame(_fixture.Shell.Documents[0].Toolbox, _fixture.Shell.Documents[1].Toolbox);
        Assert.False(_fixture.Shell.Toolbox.Sections.AreShapesOpen);
    }
}
