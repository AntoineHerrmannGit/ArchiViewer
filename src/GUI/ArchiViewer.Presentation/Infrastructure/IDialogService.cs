namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Boîtes de dialogue du système, fournies par l’interface graphique.</summary>
public interface IDialogService
{
    /// <summary>Chemin choisi, ou null si l’utilisateur annule.</summary>
    string? ShowOpenFile(string filter, string? title = null);

    /// <summary>Dossier choisi, ou null si l’utilisateur annule.</summary>
    string? ShowOpenFolder(string title);

    /// <summary>Chemin choisi, ou null si l’utilisateur annule.</summary>
    string? ShowSaveFile(string filter, string defaultExtension, string? suggestedFileName = null);

    /// <summary>Question Oui / Non.</summary>
    bool Confirm(string message, string caption);

    /// <summary>Question Oui / Non / Annuler : vrai pour Oui, faux pour Non, null pour Annuler.</summary>
    bool? AskYesNoCancel(string message, string caption);

    void ShowError(string message, string caption);

    void ShowWarning(string message, string caption);

    /// <summary>Affiche la fenêtre des paramètres ; vrai si l’utilisateur a enregistré.</summary>
    bool ShowSettings(Settings.SettingsViewModel settings);

    /// <summary>Affiche le dialogue d’analyse du code ; vrai si l’utilisateur a lancé l’analyse.</summary>
    bool ShowAnalysis(CodeAnalysis.AnalysisDialogViewModel analysis);
}
