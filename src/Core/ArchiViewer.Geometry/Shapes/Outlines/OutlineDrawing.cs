namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>Manière de dessiner un contour dans l’interface.</summary>
public enum OutlineDrawing
{
    /// <summary>Rectangle, aux coins arrondis de <see cref="ShapeOutline.CornerRadius"/>.</summary>
    Box,

    /// <summary>Ellipse inscrite dans la forme.</summary>
    Ellipse,

    /// <summary>Tracé fermé rendu par <see cref="ShapeOutline.CreateFigure"/>.</summary>
    Path
}
