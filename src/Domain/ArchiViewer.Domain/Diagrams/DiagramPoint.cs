namespace ArchiViewer.Domain.Diagrams;

/// <summary>Point du canevas, par exemple un point de passage d’un lien.</summary>
public readonly record struct DiagramPoint(double X, double Y);
