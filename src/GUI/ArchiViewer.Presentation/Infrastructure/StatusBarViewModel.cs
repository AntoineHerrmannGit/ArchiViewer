using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>
/// Message de la barre d’état, partagé par tous les ViewModels. Un message peut porter un détail (liste
/// d’avertissements…), proposé par un lien à côté du message ; tout nouveau message efface le détail.
/// </summary>
public sealed class StatusBarViewModel : ObservableObject
{
    private string _message = string.Empty;
    private IReadOnlyList<string> _details = [];
    private string _detailsLabel = string.Empty;

    public string Message
    {
        get => _message;
        set => Show(value);
    }

    /// <summary>Lignes du détail ; vide s’il n’y en a pas.</summary>
    public IReadOnlyList<string> Details
    {
        get => _details;
        private set => SetProperty(ref _details, value);
    }

    /// <summary>Texte du lien qui ouvre le détail (« 3 avertissements »).</summary>
    public string DetailsLabel
    {
        get => _detailsLabel;
        private set => SetProperty(ref _detailsLabel, value);
    }

    public bool HasDetails => Details.Count > 0;

    /// <summary>Affiche un message, avec un détail facultatif.</summary>
    public void Show(string message, IReadOnlyList<string>? details = null, string? detailsLabel = null)
    {
        SetProperty(ref _message, message ?? string.Empty, nameof(Message));
        Details = details ?? [];
        DetailsLabel = Details.Count > 0 ? detailsLabel ?? string.Empty : string.Empty;
        OnPropertyChanged(nameof(HasDetails));
    }
}
