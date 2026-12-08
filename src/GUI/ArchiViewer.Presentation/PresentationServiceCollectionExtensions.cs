using ArchiViewer.Editing;
using ArchiViewer.Layout;
using ArchiViewer.Persistence;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Presentation.Properties;
using ArchiViewer.Presentation.Shell;
using ArchiViewer.Presentation.Toolbox;
using ArchiViewer.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Presentation;

/// <summary>Enregistrement des ViewModels et des services dont ils dépendent.</summary>
public static class PresentationServiceCollectionExtensions
{
    /// <summary>
    /// Enregistre les ViewModels, l’édition, la mise en page, la persistance et les paramètres.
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

        services.TryAddSingleton<DiagramAppearance>();
        services.TryAddSingleton<StatusBarViewModel>();
        services.TryAddSingleton<DiagramViewModel>();
        services.TryAddSingleton<PropertiesViewModel>();
        services.TryAddSingleton<LayoutCommand>();
        services.TryAddSingleton<ToolboxViewModel>();
        services.TryAddSingleton<MainWindowViewModel>();
        return services;
    }
}
