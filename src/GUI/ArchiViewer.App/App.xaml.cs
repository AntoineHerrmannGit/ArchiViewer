using System.Windows;
using System.Windows.Threading;
using ArchiViewer.Analysis.DotNet;
using ArchiViewer.App.Services;
using ArchiViewer.Editing.Text;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Layout.Physics;
using ArchiViewer.Presentation;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Presentation.Shell;
using ArchiViewer.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.App;

/// <summary>Point d’entrée : composition des services, fenêtre principale, fenêtre d’erreur.</summary>
public partial class App : Application
{
    private ServiceProvider? _services;
    private bool _exceptionWindowShown;

    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _services = new ServiceCollection().AddArchiViewerApplication().BuildServiceProvider();

        var shell = _services.GetRequiredService<MainWindowViewModel>();
        var window = new MainWindow(shell);
        MainWindow = window;
        shell.Initialize();
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        ShowExceptionWindow(e.Exception);
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        e.SetObserved();
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
            return;

        Dispatcher.BeginInvoke(() => ShowExceptionWindow(e.Exception));
    }

    /// <summary>Une erreur inattendue ferme la fenêtre principale ; l’application s’arrête avec la fenêtre d’erreur.</summary>
    private void ShowExceptionWindow(Exception exception)
    {
        if (_exceptionWindowShown)
            return;

        _exceptionWindowShown = true;
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        var mainWindow = MainWindow;
        var exceptionWindow = new ExceptionWindow(exception);
        MainWindow = exceptionWindow;
        exceptionWindow.Closed += (_, _) => Shutdown();
        exceptionWindow.Show();
        mainWindow?.Close();
        exceptionWindow.Activate();
    }
}

/// <summary>Composition de l’application.</summary>
public static class AppServiceCollectionExtensions
{
    /// <summary>Services métier, ViewModels et implémentations WPF de leurs dépendances.</summary>
    public static IServiceCollection AddArchiViewerApplication(this IServiceCollection services)
    {
        services.AddArchiViewerStorage();
        services.AddArchiViewerPresentation();
        services.AddArchiViewerPhysicsLayout();
        services.AddArchiViewerDotNetAnalysis();
        services.AddSingleton<INodeTextMeasurer, WpfTextMeasurer>();
        services.Replace(ServiceDescriptor.Singleton<IEdgeLabelMeasurer, WpfEdgeLabelMeasurer>());
        services.AddSingleton<IDialogService, WpfDialogService>();
        services.AddSingleton<IImageLoader, WpfImageLoader>();
        services.AddSingleton<IUiTimerFactory, DispatcherTimerFactory>();
        services.AddSingleton<IThemeService, WpfThemeService>();
        services.AddSingleton<IFontCatalog, WpfFontCatalog>();
        services.AddSingleton<IDiagramImageExporter, PngDiagramExporter>();
        return services;
    }
}
