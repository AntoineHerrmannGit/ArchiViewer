using ArchiViewer.Analysis;
using ArchiViewer.Editing;
using ArchiViewer.Layout;
using ArchiViewer.Persistence;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Documents;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Presentation.Replay;
using ArchiViewer.Presentation.Shell;
using ArchiViewer.Presentation.Start;
using ArchiViewer.Presentation.Toolbox;
using ArchiViewer.Settings;
using ArchiViewer.ShapeLibrary;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Presentation;

/// <summary>Enregistrement des ViewModels et des services dont ils dépendent.</summary>
public static class PresentationServiceCollectionExtensions
{
    /// <summary>
    /// Enregistre les ViewModels, l’édition, la mise en page, la persistance, les paramètres, le catalogue des
    /// langages d’analyse (vide : l’application y ajoute les siens) et les tuiles de la page d’accueil.
    /// L’interface graphique doit fournir <see cref="IDialogService"/>, <see cref="IImageLoader"/>,
    /// <see cref="IUiTimerFactory"/>, <see cref="IThemeService"/>, <see cref="IFontCatalog"/>,
    /// <see cref="Editing.Text.INodeTextMeasurer"/> et, si besoin, des <see cref="IDiagramImageExporter"/>.
    /// </summary>
    public static IServiceCollection AddArchiViewerPresentation(this IServiceCollection services, string? settingsPath = null)
    {
        services.AddArchiViewerEditing();
        services.AddArchiViewerLayout();
        services.AddArchiViewerPersistence();
        services.AddArchiViewerSettings(settingsPath);
        services.AddArchiViewerAnalysis();
        services.AddArchiViewerShapeLibrary();

        services.TryAddSingleton<DiagramAppearance>();
        services.TryAddSingleton<StatusBarViewModel>();
        services.TryAddSingleton<ToolboxSections>();
        services.TryAddTransient<DiagramViewModel>();
        services.TryAddSingleton<IReplayDiagramFactory, ReplayDiagramFactory>();
        services.TryAddSingleton<IDocumentFactory, DocumentFactory>();
        services.TryAddSingleton<IAnalysisSnapshotStore, AnalysisSnapshotStore>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IStartAction, DrawStartAction>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IStartAction, AnalyzeStartAction>());
        services.TryAddSingleton<MainWindowViewModel>();
        return services;
    }
}
