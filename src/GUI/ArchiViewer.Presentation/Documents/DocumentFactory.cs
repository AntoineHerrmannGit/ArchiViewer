using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Properties;
using ArchiViewer.Presentation.Toolbox;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Presentation.Documents;

/// <summary>Crée les documents : chacun reçoit son propre éditeur et ses propres ViewModels.</summary>
public interface IDocumentFactory
{
    DocumentViewModel Create();
}

/// <summary>Compose un document à partir du conteneur : éditeur et canevas neufs, panneaux liés à ce canevas.</summary>
public sealed class DocumentFactory(IServiceProvider services) : IDocumentFactory
{
    public DocumentViewModel Create()
    {
        var diagram = services.GetRequiredService<DiagramViewModel>();
        var properties = ActivatorUtilities.CreateInstance<PropertiesViewModel>(services, diagram);
        var layout = ActivatorUtilities.CreateInstance<LayoutCommand>(services, diagram);
        var toolbox = ActivatorUtilities.CreateInstance<ToolboxViewModel>(services, diagram, layout);
        return new DocumentViewModel(diagram, properties, toolbox);
    }
}
