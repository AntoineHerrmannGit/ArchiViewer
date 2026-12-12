using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Presentation.Documents;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Settings;

namespace ArchiViewer.Presentation.Shell;

public sealed partial class MainWindowViewModel
{
    // ----- Fichiers -----

    /// <summary>Nouvel onglet, qui affiche la page d’accueil.</summary>
    public void New()
    {
        Diagram.FinishTitleEdit(commit: true);
        var document = AddDocument(Documents.IndexOf(ActiveDocument) + 1);
        ActiveDocument = document;
        Status.Message = "Nouvel onglet";
    }

    /// <summary>
    /// Ouvre un diagramme dans un nouvel onglet ; s’il est déjà ouvert, son onglet est affiché.
    /// Un onglet neuf resté vide est remplacé.
    /// </summary>
    public void Open()
    {
        Diagram.FinishTitleEdit(commit: true);
        var path = _dialogs.ShowOpenFile(OpenFileFilter);
        if (path is not null)
            OpenFile(path);
    }

    /// <summary>Ouvre un fichier de diagramme, ou affiche son onglet s’il est déjà ouvert.</summary>
    private void OpenFile(string path)
    {
        if (FindDocument(path) is { } existing)
        {
            ActiveDocument = existing;
            Status.Message = $"Déjà ouvert : {Path.GetFileName(path)}";
            RememberRecent(RecentItem.ForDiagram(existing.FilePath!));
            return;
        }

        if (OpenInNewTab(path) is not null)
        {
            RememberDocuments();
            RememberRecent(RecentItem.ForDiagram(Path.GetFullPath(path)));
        }
    }

    private DocumentViewModel? OpenInNewTab(string path)
    {
        DiagramDocument content;
        try
        {
            content = _files.Load(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _dialogs.ShowError($"Impossible d’ouvrir ce diagramme : {exception.Message}", Caption);
            return null;
        }

        var replaced = ActiveDocument.IsPristine ? ActiveDocument : null;
        var document = AddDocument(Documents.IndexOf(ActiveDocument) + 1);
        document.Diagram.ShowDocument(content);
        document.ShowsStartPage = false;
        document.FilePath = path;
        ActiveDocument = document;
        if (replaced is not null)
        {
            Documents.Remove(replaced);
            replaced.Diagram.Release();
        }

        Status.Message = $"Ouvert : {Path.GetFileName(path)}";
        return document;
    }

    public void Save() => Save(ActiveDocument);

    /// <summary>
    /// Enregistre un document dans son fichier, ou dans un fichier à choisir s’il n’a jamais été enregistré.
    /// </summary>
    /// <returns>Vrai si le document a été enregistré ; faux si l’utilisateur a renoncé ou si l’écriture a échoué.</returns>
    private bool Save(DocumentViewModel document)
    {
        if (document.ShowsStartPage)
            return false;

        var diagram = document.Diagram;
        diagram.FinishTitleEdit(commit: true);
        var path = document.FilePath ?? _dialogs.ShowSaveFile(DiagramFileFilter, ".json", document.Title);
        if (path is null)
            return false;

        var editor = diagram.Editor;
        var previousTitle = editor.PrepareTitleForSave(Path.GetFileNameWithoutExtension(path));
        try
        {
            _files.Save(path, editor.Document);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            editor.RestoreTitle(previousTitle);
            _dialogs.ShowError($"Impossible d’enregistrer le diagramme : {exception.Message}", Caption);
            return false;
        }

        // Une analyse enregistrée devient un diagramme ordinaire : son dernier état reste proposé par l’accueil.
        RememberAnalysisState(document, moveToTop: false);
        document.Analysis = null;
        document.ImportedFrom = null;
        document.FilePath = path;
        if (ReferenceEquals(document, ActiveDocument))
        {
            OnPropertyChanged(nameof(CurrentFile));
            OnPropertyChanged(nameof(DocumentTitle));
        }
        diagram.TextInput.Stop();
        editor.EndTextInputCoalescing();
        editor.MarkSaved();
        RememberDocuments();
        RememberRecent(RecentItem.ForDiagram(Path.GetFullPath(path)));
        Status.Message = $"Enregistré : {Path.GetFileName(path)}";
        return true;
    }

    /// <summary>
    /// Fermeture de l’application demandée. Si des onglets ont des modifications non enregistrées, propose de les
    /// enregistrer (Oui), de les abandonner (Non) ou de rester dans l’application (Annuler). Un enregistrement
    /// abandonné ou en échec annule la fermeture. Les traitements en arrière-plan sont arrêtés si l’on quitte.
    /// </summary>
    /// <returns>Vrai si l’application peut se fermer.</returns>
    public bool ConfirmShutdown()
    {
        foreach (var document in Documents)
            document.Diagram.FinishTitleEdit(commit: true);

        var modified = Documents.Where(document => document.IsDirty).ToArray();
        if (modified.Length > 0)
        {
            var message = modified.Length == 1
                ? $"Enregistrer les modifications de « {modified[0].Title} » avant de quitter ?"
                : "Enregistrer les modifications de ces diagrammes avant de quitter ?\n\n" +
                  string.Join("\n", modified.Select(document => $"• {document.Title}"));
            switch (_dialogs.AskYesNoCancel(message, Caption))
            {
                case null:
                    return false;
                case true:
                    foreach (var document in modified)
                    {
                        // L’onglet est affiché : l’utilisateur voit quel diagramme il enregistre.
                        ActiveDocument = document;
                        if (!Save(document))
                            return false;
                    }
                    break;
            }
        }

        foreach (var document in Documents)
            document.Diagram.CancelBackgroundWork();
        return true;
    }

    private void Export(IDiagramExporter exporter)
    {
        Diagram.FinishTitleEdit(commit: true);
        var path = _dialogs.ShowSaveFile(exporter.FileFilter, exporter.DefaultExtension, Diagram.Editor.Document.Title);
        if (path is null)
            return;

        try
        {
            _files.Export(path, Diagram.Editor.Document, exporter);
            Status.Message = $"Export {exporter.FormatName} : {Path.GetFileName(path)}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _dialogs.ShowError($"Impossible d’exporter le fichier {exporter.FormatName} : {exception.Message}", Caption);
        }
    }

    private void ExportImage(IDiagramImageExporter exporter)
    {
        var diagram = Diagram;
        diagram.FinishTitleEdit(commit: true);
        var suggestedName = CurrentFile is null ? diagram.Editor.Document.Title : Path.GetFileNameWithoutExtension(CurrentFile);
        var path = _dialogs.ShowSaveFile(exporter.FileFilter, exporter.DefaultExtension, suggestedName);
        if (path is null)
            return;

        try
        {
            exporter.Export(diagram, path);
            Status.Message = $"Export {exporter.FormatName} : {Path.GetFileName(path)}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                              ArgumentException or InvalidOperationException or NotSupportedException)
        {
            _dialogs.ShowError($"Impossible d’exporter le diagramme en {exporter.FormatName} : {exception.Message}", Caption);
        }
    }

    /// <summary>Mémorise les onglets ouverts (dans leur ordre) et l’onglet actif.</summary>
    private void RememberDocuments()
    {
        var updated = WithOpenTabs();
        if (updated.Equals(_settings))
            return;

        _settings = updated;
        try
        {
            _settingsStore.Save(_settings);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowWarning(
                $"Le diagramme a été chargé ou enregistré, mais son chemin n’a pas pu être mémorisé : {exception.Message}",
                Caption);
        }
    }

    /// <summary>Paramètres avec les onglets à rouvrir : diagrammes enregistrés et analyses, dans l’ordre des onglets.</summary>
    private UserSettings WithOpenTabs()
    {
        var tabs = new List<RecentItem>();
        int? active = null;
        foreach (var document in Documents)
        {
            if (ToOpenTab(document) is not { } tab)
                continue;
            if (ReferenceEquals(document, ActiveDocument))
                active = tabs.Count;
            tabs.Add(tab);
        }

        return _settings with
        {
            OpenTabs = tabs,
            ActiveTabIndex = active,
            LastDocumentPath = ActiveDocument.FilePath ?? _settings.LastDocumentPath
        };
    }

    private static RecentItem? ToOpenTab(DocumentViewModel document) =>
        document.FilePath is { } path ? RecentItem.ForDiagram(path)
        : document.Analysis is { } origin && !document.ShowsStartPage ? ToRecent(origin)
        : null;

    /// <summary>Fermeture de l’application : mémorise l’état des analyses et les onglets, pour les rouvrir au démarrage.</summary>
    public void Shutdown()
    {
        foreach (var document in Documents)
            RememberAnalysisState(document, moveToTop: false, quiet: true);
        try
        {
            RememberDocumentsSilently();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // L’application se ferme : l’échec n’empêche pas la fermeture.
        }
    }

    private void RememberDocumentsSilently()
    {
        var updated = WithOpenTabs();
        if (updated.Equals(_settings))
            return;
        _settings = updated;
        _settingsStore.Save(_settings);
    }
}
