using ArchiViewer.Presentation.Shell;

namespace ArchiViewer.Presentation.Start;

/// <summary>« Dessiner » : le canevas vierge remplace la page d’accueil.</summary>
public sealed class DrawStartAction : IStartAction
{
    public string Title => "Dessiner";
    public string Description => "Partir d’un diagramme vierge et le composer à la main.";
    public string Icon => "✎";
    public int Order => 0;
    public bool IsAvailable => true;

    public Task ExecuteAsync(MainWindowViewModel shell)
    {
        shell.StartDrawing();
        return Task.CompletedTask;
    }
}
