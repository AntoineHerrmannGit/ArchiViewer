using ArchiViewer.Analysis;
using ArchiViewer.Presentation.CodeAnalysis;
using ArchiViewer.Presentation.Documents;

namespace ArchiViewer.Presentation.Shell;

/// <summary>
/// Analyse du code : dialogue, traitement en arrière-plan dans l’onglet visé (voile « occupé », Annuler),
/// optimisation facultative, bilan et avertissements dans la barre d’état, mémorisation dans les récents.
/// </summary>
public sealed partial class MainWindowViewModel
{
    public const string AnalysisCaption = "Analyse du code";

    /// <summary>Avertissements affichés au plus dans le détail ; les suivants sont comptés.</summary>
    public const int MaximumDetailLines = 30;

    /// <summary>Ouvre le dialogue d’analyse puis lance l’analyse demandée.</summary>
    public async Task AnalyzeCodeAsync()
    {
        if (_analyzers.Analyzers.Count == 0)
            return;

        Diagram.FinishTitleEdit(commit: true);
        var dialog = new AnalysisDialogViewModel(_analyzers, _settings, _dialogs);
        if (!_dialogs.ShowAnalysis(dialog) || dialog.Result is not { } request)
            return;

        if (dialog.UpdatedSettings is { } updated && !updated.Equals(_settings))
        {
            _settings = updated;
            try
            {
                _settingsStore.Save(updated);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _dialogs.ShowWarning($"Les options d’analyse n’ont pas pu être mémorisées : {exception.Message}", AnalysisCaption);
            }
        }

        if (FindAnalysisDocument(request.Analyzer.Id, request.SourcePath) is { } open)
        {
            ActiveDocument = open;
            if (open.Diagram.IsBusy)
            {
                Status.Message = $"« {open.Title} » est déjà en cours de traitement";
                return;
            }
            if (!_dialogs.Confirm($"« {open.Title} » est déjà ouvert. Remplacer son diagramme par une nouvelle analyse ?", AnalysisCaption))
            {
                Status.Message = $"Déjà ouvert : {open.Title}";
                return;
            }
            await RunAnalysisAsync(request, open);
            return;
        }

        await RunAnalysisAsync(request, target: null);
    }

    /// <summary>
    /// Analyse dans <paramref name="target"/> (nouvelle analyse d’un onglet déjà ouvert) ou dans l’onglet actif
    /// s’il est vierge, sinon dans un nouvel onglet. Annulée ou en échec, l’onglet revient à son état précédent.
    /// </summary>
    private async Task RunAnalysisAsync(AnalysisRequest request, DocumentViewModel? target, Guid? snapshotId = null)
    {
        Diagram.FinishTitleEdit(commit: true);
        var document = target ?? TargetDocument();
        ActiveDocument = document;
        var origin = new AnalysisOrigin(request.Analyzer.Id, request.SourcePath, request.Options, snapshotId ?? Guid.NewGuid());
        var name = Path.GetFileName(request.SourcePath.TrimEnd('\\', '/'));
        var previous = (document.Analysis, document.ShowsStartPage);
        if (target is null)
        {
            document.ShowsStartPage = false;
            document.Analysis = origin;
        }

        void Restore()
        {
            document.Analysis = previous.Analysis;
            document.ShowsStartPage = previous.ShowsStartPage;
        }

        AnalysisResult result;
        try
        {
            var options = new AnalysisOptionValues(request.Options);
            result = await document.Diagram.RunExclusiveAsync(
                $"Analyse de « {name} »…", token => request.Analyzer.Analyze(request.SourcePath, options, token));
        }
        catch (OperationCanceledException)
        {
            if (document.Diagram.IsReleased)
                return;
            Restore();
            Status.Message = $"Analyse annulée : {name}";
            return;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            if (document.Diagram.IsReleased)
                return;
            Restore();
            _dialogs.ShowError($"Impossible d’analyser « {name} » : {exception.Message}", AnalysisCaption);
            return;
        }

        if (document.Diagram.IsReleased)
            return;

        document.Diagram.ShowDocument(result.Document);
        document.ShowsStartPage = false;
        document.Analysis = origin;
        TrySaveSnapshot(origin, document);
        RememberRecent(ToRecent(origin));
        RememberDocuments();

        var message = $"Analyse terminée : {result.Summary}";
        if (request.Optimize && result.Document.Nodes.Count >= 2 && document.Toolbox.OptimizeCommand.CanExecute(null))
        {
            Status.Message = message;
            await document.Toolbox.OptimizeCommand.ExecuteAsync(null);
            if (document.Diagram.IsReleased)
                return;
            // Le résultat optimisé devient la référence : seules les retouches suivantes rendent l’onglet « modifié ».
            document.Diagram.Editor.MarkSaved();
            TrySaveSnapshot(origin, document, quiet: true);
            message += $" — {Status.Message}";
        }

        var warnings = result.Warnings.Select(warning => warning.ToString()).ToArray();
        Status.Show(message, warnings, warnings.Length == 1 ? "1 avertissement" : $"{warnings.Length} avertissements");
    }

    /// <summary>Affiche le détail du message de la barre d’état (avertissements de la dernière analyse).</summary>
    private void ShowStatusDetails()
    {
        if (!Status.HasDetails)
            return;

        var lines = Status.Details.Take(MaximumDetailLines).Select(line => $"• {line}").ToList();
        if (Status.Details.Count > MaximumDetailLines)
            lines.Add($"… et {Status.Details.Count - MaximumDetailLines} autres");
        _dialogs.ShowWarning(
            "Le diagramme a été construit malgré ces problèmes :\n\n" + string.Join("\n", lines),
            $"{AnalysisCaption} — {Status.DetailsLabel}");
    }
}
