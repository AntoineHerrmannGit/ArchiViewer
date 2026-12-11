using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Un lien et ses deux formes, telles qu’elles sont placées.</summary>
public sealed record EdgeLink(DiagramEdge Edge, DiagramNode Source, DiagramNode Target);
