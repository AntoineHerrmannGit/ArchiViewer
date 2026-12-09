namespace ArchiViewer.Presentation.Diagram;

/// <summary>Place à ajouter au canevas : avant (décale le diagramme) et après.</summary>
public readonly record struct CanvasGrowth(double PrependX, double PrependY, double AppendX, double AppendY)
{
    public bool IsEmpty => PrependX == 0 && PrependY == 0 && AppendX == 0 && AppendY == 0;
}
