using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>Élément dessiné sur le canevas (forme ou lien).</summary>
public abstract class CanvasItemViewModel : ObservableObject
{
    private bool _isSelected;
    private int _zIndex;

    public abstract Guid Id { get; }

    /// <summary>Position de l’élément sur le canevas (les liens sont dessinés en coordonnées absolues).</summary>
    public virtual double Left => 0;

    public virtual double Top => 0;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetProperty(ref _isSelected, value))
                OnSelectionChanged();
        }
    }

    /// <summary>Ordre d’affichage : liens sur les indices pairs, formes sur les impairs (plan × 2 [+ 1]).</summary>
    public int ZIndex
    {
        get => _zIndex;
        private set => SetProperty(ref _zIndex, value);
    }

    /// <summary>Relit le plan de l’élément.</summary>
    public void UpdateZIndex() => ZIndex = (int)Math.Clamp(ComputeZIndex(), int.MinValue, (long)int.MaxValue - 10);

    /// <summary>Relit le modèle et notifie toutes les propriétés.</summary>
    public void Refresh()
    {
        UpdateZIndex();
        OnPropertyChanged(string.Empty);
    }

    protected abstract long ComputeZIndex();

    protected virtual void OnSelectionChanged() { }
}
