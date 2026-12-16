using ArchiViewer.Presentation.Diagram;

namespace ArchiViewer.Presentation.Replay;

/// <summary>Crée le diagramme, distinct de celui de l’onglet, sur lequel une relecture est jouée.</summary>
public interface IReplayDiagramFactory
{
    DiagramViewModel Create();
}
