using ArchiViewer.Presentation.CodeAnalysis;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Presentation.Settings;

namespace ArchiViewer.Tests.Support;

/// <summary>Dialogues factices : réponses mises en file par le test, messages affichés mémorisés.</summary>
public sealed class FakeDialogService : IDialogService
{
    public Queue<string?> OpenResults { get; } = new();
    public Queue<string?> SaveResults { get; } = new();
    public bool ConfirmResult { get; set; } = true;
    public List<string> Confirmations { get; } = [];
    public List<string> Errors { get; } = [];
    public List<string> Warnings { get; } = [];
    public List<(string Filter, string Extension, string? Name)> SaveRequests { get; } = [];
    public Func<SettingsViewModel, bool>? SettingsHandler { get; set; }
    public Queue<string?> OpenFolderResults { get; } = new();

    /// <summary>Réponse au dialogue d’analyse : remplit le ViewModel, renvoie vrai pour « Analyser ».</summary>
    public Func<AnalysisDialogViewModel, bool>? AnalysisHandler { get; set; }
    public List<AnalysisDialogViewModel> AnalysisDialogs { get; } = [];
    public List<string> OpenFileFilters { get; } = [];

    public string? ShowOpenFile(string filter, string? title = null)
    {
        OpenFileFilters.Add(filter);
        return OpenResults.Count > 0 ? OpenResults.Dequeue() : null;
    }

    public string? ShowOpenFolder(string title) => OpenFolderResults.Count > 0 ? OpenFolderResults.Dequeue() : null;

    public bool ShowAnalysis(AnalysisDialogViewModel analysis)
    {
        AnalysisDialogs.Add(analysis);
        return AnalysisHandler?.Invoke(analysis) ?? false;
    }

    public string? ShowSaveFile(string filter, string defaultExtension, string? suggestedFileName = null)
    {
        SaveRequests.Add((filter, defaultExtension, suggestedFileName));
        return SaveResults.Count > 0 ? SaveResults.Dequeue() : null;
    }

    public bool Confirm(string message, string caption)
    {
        Confirmations.Add(message);
        return ConfirmResult;
    }

    /// <summary>Réponse à « Oui / Non / Annuler » (null = Annuler).</summary>
    public bool? YesNoCancelResult { get; set; }
    public List<string> YesNoCancelQuestions { get; } = [];

    public bool? AskYesNoCancel(string message, string caption)
    {
        YesNoCancelQuestions.Add(message);
        return YesNoCancelResult;
    }

    public void ShowError(string message, string caption) => Errors.Add(message);

    public void ShowWarning(string message, string caption) => Warnings.Add(message);

    public bool ShowSettings(SettingsViewModel settings) => SettingsHandler?.Invoke(settings) ?? false;
}
