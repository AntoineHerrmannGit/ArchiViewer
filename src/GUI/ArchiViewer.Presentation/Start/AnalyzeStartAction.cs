using ArchiViewer.Analysis;
using ArchiViewer.Presentation.Shell;

namespace ArchiViewer.Presentation.Start;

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
