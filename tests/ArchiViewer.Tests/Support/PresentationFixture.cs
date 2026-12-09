using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing.Text;
using ArchiViewer.Layout;
using ArchiViewer.Presentation;
using ArchiViewer.Presentation.CodeAnalysis;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Presentation.Properties;
using ArchiViewer.Presentation.Settings;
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

public sealed class FakeDialogService : IDialogService
{
    public Queue<string?> OpenResults { get; } = new();
    public Queue<string?> SaveResults { get; } = new();
    public bool ConfirmResult { get; set; } = true;
    public List<string> Confirmations { get; } = [];
    public List<string> Errors { get; } = [];
    public List<string> Warnings { get; } = [];
    public List<(string Filter, string Extension, string? Name)> SaveRequests { get; } = [];
    public Func<SettingsViewModel, bool>? SettingsHandler { get; set; }
    public Queue<string?> OpenFolderResults { get; } = new();

    /// <summary>Réponse au dialogue d’analyse : remplit le ViewModel, renvoie vrai pour « Analyser ».</summary>
    public Func<AnalysisDialogViewModel, bool>? AnalysisHandler { get; set; }
    public List<AnalysisDialogViewModel> AnalysisDialogs { get; } = [];
    public List<string> OpenFileFilters { get; } = [];

    public string? ShowOpenFile(string filter, string? title = null)
    {
        OpenFileFilters.Add(filter);
        return OpenResults.Count > 0 ? OpenResults.Dequeue() : null;
    }

    public string? ShowOpenFolder(string title) => OpenFolderResults.Count > 0 ? OpenFolderResults.Dequeue() : null;

    public bool ShowAnalysis(AnalysisDialogViewModel analysis)
    {
        AnalysisDialogs.Add(analysis);
        return AnalysisHandler?.Invoke(analysis) ?? false;
    }

    public string? ShowSaveFile(string filter, string defaultExtension, string? suggestedFileName = null)
    {
        SaveRequests.Add((filter, defaultExtension, suggestedFileName));
        return SaveResults.Count > 0 ? SaveResults.Dequeue() : null;
    }

    public bool Confirm(string message, string caption)
    {
        Confirmations.Add(message);
        return ConfirmResult;
    }

    /// <summary>Réponse à « Oui / Non / Annuler » (null = Annuler).</summary>
    public bool? YesNoCancelResult { get; set; }
    public List<string> YesNoCancelQuestions { get; } = [];

    public bool? AskYesNoCancel(string message, string caption)
    {
        YesNoCancelQuestions.Add(message);
        return YesNoCancelResult;
    }

    public void ShowError(string message, string caption) => Errors.Add(message);

    public void ShowWarning(string message, string caption) => Warnings.Add(message);

    public bool ShowSettings(SettingsViewModel settings) => SettingsHandler?.Invoke(settings) ?? false;
}

public sealed class FakeTimerFactory : IUiTimerFactory
{
    public List<FakeTimer> Timers { get; } = [];

    public IUiTimer Create(TimeSpan interval)
    {
        var timer = new FakeTimer(interval);
        Timers.Add(timer);
        return timer;
    }
}

public sealed class FakeTimer(TimeSpan interval) : IUiTimer
{
    public TimeSpan Interval { get; } = interval;
    public bool IsRunning { get; private set; }

    public event EventHandler? Tick;

    public void Restart() => IsRunning = true;

    public void Stop() => IsRunning = false;

    /// <summary>Simule l’écoulement du délai.</summary>
    public void Fire()
    {
        if (IsRunning)
            Tick?.Invoke(this, EventArgs.Empty);
    }
}

public sealed class FakeImageLoader : IImageLoader
{
    public byte[] Data { get; set; } = [1, 2, 3];
    public Exception? Failure { get; set; }

    public byte[] Load(string path) => Failure is { } failure ? throw failure : Data;
}

public sealed class FakeThemeService : IThemeService
{
    public List<AppTheme> Applied { get; } = [];

    public void Apply(AppTheme theme) => Applied.Add(theme);
}

public sealed class FakeFontCatalog : IFontCatalog
{
    public IReadOnlyList<string> FontFamilies { get; } = ["Arial", "Consolas", "Segoe UI"];
}
