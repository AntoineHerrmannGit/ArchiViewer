using ArchiViewer.Persistence.Import;

namespace ArchiViewer.Presentation.Shell;

/// <summary>Fichier › Importer : un diagramme d’un autre format, ouvert dans un nouvel onglet non enregistré.</summary>
public sealed partial class MainWindowViewModel
{
    private const string ImportCaption = "Import";

    /// <summary>Entrées du sous-menu Fichier › Importer, une par format.</summary>
    public IReadOnlyList<ExportMenuItem> ImportItems { get; }

    /// <summary>
    /// Importe un fichier dans un nouvel onglet : le diagramme n’est lié à aucun fichier et compte comme modifié.
    /// Des formes sans position sont posées en grille puis rangées par le moteur conseillé.
    /// </summary>
    public async Task ImportAsync(IDiagramImporter importer)
    {
        Diagram.FinishTitleEdit(commit: true);
        var path = _dialogs.ShowOpenFile($"{importer.FileFilter}|Tous les fichiers|*.*");
        if (path is null)
            return;

        DiagramImport result;
        try
        {
            result = _files.Import(path, importer);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _dialogs.ShowError($"Impossible d’importer ce fichier {importer.FormatName} : {exception.Message}", ImportCaption);
            return;
        }

        var replaced = ActiveDocument.IsPristine ? ActiveDocument : null;
        var document = AddDocument(Documents.IndexOf(ActiveDocument) + 1);
        if (result.Document.Title == Domain.Diagrams.DiagramDocument.UntitledTitle)
            result.Document.Title = Path.GetFileNameWithoutExtension(path);
        document.Diagram.ShowDocument(result.Document);
        document.Diagram.Editor.MarkUnsaved();
        document.ImportedFrom = path;
        document.ShowsStartPage = false;
        ActiveDocument = document;
        if (replaced is not null)
        {
            Documents.Remove(replaced);
            replaced.Diagram.Release();
        }

        var message = $"Import {importer.FormatName} : {Path.GetFileName(path)}";
        Status.Message = message;
        if (result.NeedsLayout && result.Document.Nodes.Count >= 2 && document.Toolbox.OptimizeCommand.CanExecute(null))
        {
            await document.Toolbox.OptimizeCommand.ExecuteAsync(null);
            if (!document.Diagram.IsReleased)
                Status.Message = $"{message} — {Status.Message}";
        }
    }
}
