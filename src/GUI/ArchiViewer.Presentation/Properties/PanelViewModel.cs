using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Properties;

/// <summary>
/// Base des sections du panneau : pendant <see cref="Refresh"/>, les valeurs relues du modèle
/// sont affichées sans être renvoyées à l’éditeur.
/// </summary>
public abstract class PanelViewModel : ObservableObject
{
    private bool _isVisible;

    protected bool IsRefreshing { get; private set; }

    public bool IsVisible
    {
        get => _isVisible;
        protected set => SetProperty(ref _isVisible, value);
    }

    /// <summary>Relit la sélection.</summary>
    public void Refresh()
    {
        IsRefreshing = true;
        try
        {
            OnRefresh();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    protected abstract void OnRefresh();

    /// <summary>Change une valeur saisie et l’applique, sauf pendant une relecture.</summary>
    protected bool Edit<T>(ref T field, T value, Action<T> apply, [CallerMemberName] string? propertyName = null)
    {
        if (!SetProperty(ref field, value, propertyName))
            return false;
        if (!IsRefreshing)
            apply(value);
        return true;
    }
}
