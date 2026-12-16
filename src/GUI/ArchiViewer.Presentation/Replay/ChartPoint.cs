namespace ArchiViewer.Presentation.Replay;

/// <summary>Point d’une courbe, en coordonnées réduites : X et Y de 0 à 1, Y = 0 en bas.</summary>
public readonly record struct ChartPoint(double X, double Y);
