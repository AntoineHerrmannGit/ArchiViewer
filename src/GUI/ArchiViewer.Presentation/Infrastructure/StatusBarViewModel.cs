using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Message de la barre d’état, partagé par tous les ViewModels.</summary>
public sealed class StatusBarViewModel : ObservableObject
{
    private string _message = string.Empty;

    public string Message
    {
        get => _message;
        set => SetProperty(ref _message, value);
    }
}
