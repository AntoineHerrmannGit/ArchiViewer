namespace ArchiViewer.Layout.Physics.Model;

/// <summary>Copie des positions et des ancrages, pour essayer un mouvement puis revenir en arrière.</summary>
internal sealed record LayoutSnapshot(double[] CenterX, double[] CenterY, double[] AnchorX, double[] AnchorY);
