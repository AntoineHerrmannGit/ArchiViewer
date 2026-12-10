using ArchiViewer.Analysis.DotNet;
using ArchiViewer.Analysis.Text;
using ArchiViewer.App.Services;
using ArchiViewer.Editing.Text;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Layout.Layered;
using ArchiViewer.Layout.Physics;
using ArchiViewer.Presentation;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.App;

/// <summary>Composition de l’application.</summary>
public static class AppServiceCollectionExtensions
{
    /// <summary>Services métier, ViewModels et implémentations WPF de leurs dépendances.</summary>
    public static IServiceCollection AddArchiViewerApplication(this IServiceCollection services)
    {
        services.AddArchiViewerStorage();
        services.AddArchiViewerPresentation();
        services.AddArchiViewerPhysicsLayout();
        services.AddArchiViewerLayeredLayout();
        services.AddArchiViewerDotNetAnalysis();
        services.AddSingleton<INodeTextMeasurer, WpfTextMeasurer>();
        services.Replace(ServiceDescriptor.Singleton<IEdgeLabelMeasurer, WpfEdgeLabelMeasurer>());
        services.Replace(ServiceDescriptor.Singleton<IAnalysisTextMeasurer, WpfAnalysisTextMeasurer>());
        services.AddSingleton<IDialogService, WpfDialogService>();
        services.AddSingleton<IImageLoader, WpfImageLoader>();
        services.AddSingleton<IShapeImageRenderer, WpfShapeImageRenderer>();
        services.AddSingleton<IUiTimerFactory, DispatcherTimerFactory>();
        services.AddSingleton<IThemeService, WpfThemeService>();
        services.AddSingleton<IFontCatalog, WpfFontCatalog>();
        services.AddSingleton<IDiagramImageExporter, PngDiagramExporter>();
        return services;
    }
}
