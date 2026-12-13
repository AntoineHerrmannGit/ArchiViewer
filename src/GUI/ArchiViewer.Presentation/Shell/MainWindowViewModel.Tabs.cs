using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Documents;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Settings;

namespace ArchiViewer.Presentation.Shell;

public sealed partial class MainWindowViewModel
{
    // ----- Onglets -----

    /// <summary>Met à jour Annuler, Rétablir et Tout sélectionner (historique, onglet actif ou état occupé changés).</summary>
    private void RefreshEditCommands()
    {
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
        SelectAllCommand.NotifyCanExecuteChanged();
    }

    private DocumentViewModel AddDocument(int? index = null)
    {
        var document = _documentFactory.Create();
        document.CloseRequested += (_, _) => Close(document);
        document.Diagram.Editor.HistoryChanged += (_, _) =>
        {
            if (!ReferenceEquals(document, ActiveDocument))
                return;
            RefreshEditCommands();
        };
        document.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(DocumentViewModel.ShowsStartPage) or nameof(DocumentViewModel.Title) &&
                ReferenceEquals(document, ActiveDocument))
            {
                RaiseStartPageChanged();
                OnPropertyChanged(nameof(DocumentTitle));
            }
        };
        document.Diagram.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(DiagramViewModel.IsBusy) || !ReferenceEquals(document, ActiveDocument))
                return;
            RefreshEditCommands();
        };
        Documents.Insert(index ?? Documents.Count, document);
        return document;
    }

    /// <summary>Ferme un onglet, après confirmation s’il a des modifications non enregistrées.</summary>
    public void Close(DocumentViewModel document)
    {
        var index = Documents.IndexOf(document);
        if (index < 0)
            return;

        document.Diagram.FinishTitleEdit(commit: true);
        if (document.IsDirty &&
            !_dialogs.Confirm($"Fermer « {document.Title} » sans enregistrer les modifications ?", Caption))
            return;

        RememberAnalysisState(document, moveToTop: true);
        if (Documents.Count == 1)
            AddDocument();
        if (ReferenceEquals(document, ActiveDocument))
            ActiveDocument = Documents[index + 1 < Documents.Count ? index + 1 : index - 1];

        Documents.Remove(document);
        document.Diagram.Release();
        Status.Message = $"Fermé : {document.Title}";
        RememberDocuments();
    }

    private void ActivateRelative(int offset)
    {
        if (Documents.Count < 2)
            return;
        var index = Documents.IndexOf(ActiveDocument);
        ActiveDocument = Documents[(index + offset + Documents.Count) % Documents.Count];
    }

    private DocumentViewModel? FindDocument(string path) =>
        Documents.FirstOrDefault(document => document.FilePath is { } file && SamePath(file, path));

    private static bool SamePath(string? left, string? right)
    {
        if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
            return false;
        try
        {
            return string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }
    }

    public void SetTabPlacement(DocumentTabPlacement placement)
    {
        if (!Enum.IsDefined(placement) || placement == _settings.TabPlacement)
            return;

        var updated = _settings with { TabPlacement = placement };
        try
        {
            _settingsStore.Save(updated);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError($"Impossible d’enregistrer les paramètres : {exception.Message}", "Paramètres");
            return;
        }

        _settings = updated;
        OnPropertyChanged(nameof(TabPlacement));
        Status.Message = $"Onglets placés : {Labels.TabPlacements.First(option => option.Value == placement).Label.ToLowerInvariant()}";
    }
}
