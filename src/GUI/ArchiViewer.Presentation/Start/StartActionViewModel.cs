using ArchiViewer.Presentation.Shell;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Start;

/// <summary>Tuile de la page d’accueil.</summary>
public sealed class StartActionViewModel(IStartAction action, MainWindowViewModel shell)
{
    public string Title => action.Title;
    public string Description => action.Description;
    public string Icon => action.Icon;
    public AsyncRelayCommand Command { get; } = new(() => action.ExecuteAsync(shell));
}
