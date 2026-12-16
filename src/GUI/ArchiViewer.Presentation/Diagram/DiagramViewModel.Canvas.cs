using System.Globalization;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Presentation.Diagram;

public sealed partial class DiagramViewModel
{
    // ----- Zoom et canevas -----

    public double Zoom
    {
        get => _zoom;
        private set
        {
            if (SetProperty(ref _zoom, value))
                OnPropertyChanged(nameof(ZoomText));
        }
    }

    public string ZoomText => Zoom.ToString("P0", CultureInfo.CurrentCulture);

    public double CanvasWidth
    {
        get => _canvasWidth;
        private set => SetProperty(ref _canvasWidth, value);
    }

    public double CanvasHeight
    {
        get => _canvasHeight;
        private set => SetProperty(ref _canvasHeight, value);
    }

    public Size2D CanvasSize => new(CanvasWidth, CanvasHeight);

    /// <summary>Centre de la zone visible, en coordonnées du canevas (tenu à jour par la vue).</summary>
    public Point2D ViewportCenter { get; set; } = new(CanvasExtent.InitialWidth / 2, CanvasExtent.InitialHeight / 2);

    /// <summary>Rectangle de sélection en cours, ou null.</summary>
    public Rect2D? MarqueeBounds
    {
        get => _marqueeBounds;
        private set
        {
            if (SetProperty(ref _marqueeBounds, value))
                OnPropertyChanged(nameof(IsMarqueeVisible));
        }
    }

    /// <summary>Le rectangle n’apparaît qu’au-delà de 3 pixels.</summary>
    public bool IsMarqueeVisible => MarqueeBounds is { } bounds && (bounds.Width > 3 || bounds.Height > 3);

    /// <summary>Applique un zoom borné entre 25 % et 250 %, arrondi au centième ; renvoie le zoom retenu.</summary>
    public double SetZoom(double zoom)
    {
        Zoom = Math.Clamp(Math.Round(zoom, 2), MinimumZoom, MaximumZoom);
        return Zoom;
    }

    /// <summary>
    /// Agrandit le canevas ; la place ajoutée à gauche ou en haut décale tout le diagramme
    /// (historique et geste en cours compris).
    /// </summary>
    public void ExpandCanvas(CanvasGrowth growth)
    {
        if (growth.IsEmpty)
            return;

        CanvasWidth += growth.PrependX + growth.AppendX;
        CanvasHeight += growth.PrependY + growth.AppendY;
        if (growth.PrependX == 0 && growth.PrependY == 0)
            return;

        var shift = new Vector2D(growth.PrependX, growth.PrependY);
        Editor.TranslateAll(shift.X, shift.Y);
        CanvasShifted?.Invoke(this, shift);
        _gesture = _gesture.Translate(shift);
        if (MarqueeBounds is { } marquee)
            MarqueeBounds = marquee with { X = marquee.X + shift.X, Y = marquee.Y + shift.Y };
        ShiftLinePreview(shift);
        ViewportCenter += shift;
    }

    /// <summary>Fixe la taille du canevas (bouton « ajuster », nouveau document).</summary>
    public void SetCanvasSize(double width, double height)
    {
        CanvasWidth = width;
        CanvasHeight = height;
    }

    public void ResetCanvasExtent() => SetCanvasSize(CanvasExtent.InitialWidth, CanvasExtent.InitialHeight);

    /// <summary>Point à placer au centre de la vue : centre moyen des formes, ou centre du canevas.</summary>
    public Point2D GetRecenterPoint()
    {
        var nodes = Editor.Document.Nodes;
        return nodes.Count == 0
            ? new Point2D(CanvasWidth / 2, CanvasHeight / 2)
            : new Point2D(nodes.Average(node => node.X + node.Width / 2), nodes.Average(node => node.Y + node.Height / 2));
    }

    public void RequestRecenter() => RecenterRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Demande à la vue de montrer toute la zone <paramref name="area"/> (relecture recadrée en continu).</summary>
    public void RequestShowArea(Rect2D area) => ShowAreaRequested?.Invoke(this, area);
}
