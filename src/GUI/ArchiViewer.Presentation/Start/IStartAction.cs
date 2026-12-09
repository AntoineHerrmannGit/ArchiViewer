using ArchiViewer.Analysis;
using ArchiViewer.Presentation.Shell;

namespace ArchiViewer.Presentation.Start;

/// <summary>
/// Tuile de la page d’accueil (« Dessiner », « Analyser du code »…). Ajouter une tuile revient à implémenter
/// cette interface et à l’enregistrer avec <c>TryAddEnumerable</c> : la page d’accueil n’est pas modifiée.
/// L’action porte sur l’onglet actif, qui affiche la page d’accueil.
/// </summary>
public interface IStartAction
{
    /// <summary>Titre de la tuile.</summary>
    string Title { get; }

    /// <summary>Une ligne sous le titre.</summary>
    string Description { get; }

    /// <summary>Symbole affiché en grand (un caractère).</summary>
    string Icon { get; }

    /// <summary>Position : les tuiles sont triées par ordre croissant.</summary>
    int Order { get; }

    /// <summary>Faux pour masquer la tuile (aucun langage d’analyse enregistré…).</summary>
    bool IsAvailable { get; }

    Task ExecuteAsync(MainWindowViewModel shell);
}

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

/// <summary>« Analyser du code » : ouvre le dialogue d’analyse.</summary>
public sealed class AnalyzeStartAction(ICodeAnalyzerCatalog catalog) : IStartAction
{
    public string Title => "Analyser du code";
    public string Description => "Construire le diagramme des dépendances d’une solution ou d’un projet.";
    public string Icon => "⌕";
    public int Order => 10;
    public bool IsAvailable => catalog.Analyzers.Count > 0;

    public Task ExecuteAsync(MainWindowViewModel shell) => shell.AnalyzeCodeAsync();
}
