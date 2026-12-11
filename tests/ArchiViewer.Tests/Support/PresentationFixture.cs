using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing.Text;
using ArchiViewer.Layout;
using ArchiViewer.Presentation;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Presentation.Properties;
using ArchiViewer.Presentation.Shell;
using ArchiViewer.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Support;

/// <summary>ViewModels réels composés par injection, avec des doublures pour l’interface graphique.</summary>
public sealed class PresentationFixture : IDisposable
{
    private readonly ServiceProvider _services;

    public PresentationFixture(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddArchiViewerPresentation(Path.Combine(Directory.Path, "settings.json"));
        services.AddSingleton<INodeTextMeasurer>(new FakeTextMeasurer());
        services.AddSingleton<IDialogService>(Dialogs);
        services.AddSingleton<IUiTimerFactory>(Timers);
        services.AddSingleton<IImageLoader>(Images);
        services.AddSingleton<IThemeService>(Theme);
        services.AddSingleton<IFontCatalog>(new FakeFontCatalog());
        configure?.Invoke(services);
        _services = services.BuildServiceProvider();
    }

    public TemporaryDirectory Directory { get; } = new();
    public FakeDialogService Dialogs { get; } = new();
    public FakeTimerFactory Timers { get; } = new();
    public FakeImageLoader Images { get; } = new();
    public FakeThemeService Theme { get; } = new();

    public MainWindowViewModel Shell => _services.GetRequiredService<MainWindowViewModel>();
    /// <summary>Canevas de l’onglet actif.</summary>
    public DiagramViewModel Diagram => Shell.Diagram;
    /// <summary>Propriétés de l’onglet actif.</summary>
    public PropertiesViewModel Properties => Shell.Properties;
    public IUserSettingsStore SettingsStore => _services.GetRequiredService<IUserSettingsStore>();
    public ILayoutEngineCatalog Layouts => _services.GetRequiredService<ILayoutEngineCatalog>();
    public ArchiViewer.Persistence.Import.IDiagramImporterCatalog Importers =>
        _services.GetRequiredService<ArchiViewer.Persistence.Import.IDiagramImporterCatalog>();
    public string Status => Diagram.Status.Message;

    /// <summary>Charge un document de formes (et de liens) comme s’il venait d’être ouvert.</summary>
    public void Load(IEnumerable<DiagramNode> nodes, IEnumerable<DiagramEdge>? edges = null) =>
        Diagram.ShowDocument(new DiagramDocument { Nodes = nodes.ToList(), Edges = edges?.ToList() ?? [] });

    public static DiagramNode Node(double x = 100, double y = 100, Guid? group = null, string title = "Forme") =>
        new() { X = x, Y = y, GroupId = group, Title = title };

    public static DiagramEdge Edge(DiagramNode source, DiagramNode target) =>
        new() { SourceId = source.Id, TargetId = target.Id };

    public void Dispose()
    {
        _services.Dispose();
        Directory.Dispose();
    }
}
