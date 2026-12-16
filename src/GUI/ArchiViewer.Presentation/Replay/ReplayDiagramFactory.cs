using ArchiViewer.Presentation.Diagram;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Presentation.Replay;

/// <summary>Diagramme de relecture : un <see cref="DiagramViewModel"/> transitoire, avec son propre éditeur.</summary>
public sealed class ReplayDiagramFactory(IServiceProvider services) : IReplayDiagramFactory
{
    public DiagramViewModel Create() => services.GetRequiredService<DiagramViewModel>();
}
