using ArchiViewer.Analysis;
using ArchiViewer.Presentation.CodeAnalysis;
using ArchiViewer.Settings;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Presentation;

/// <summary>Dialogue « Analyser du code » : langage, source, options, validation.</summary>
public sealed class AnalysisDialogTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly FakeCodeAnalyzer _files = new("fichiers", "Fichiers", AnalysisSourceKind.File, ".faux", "Projet.txt");
    private readonly FakeCodeAnalyzer _folders = new("dossiers", "Dossiers", AnalysisSourceKind.Folder);
    private readonly FakeDialogService _dialogs = new();

    public void Dispose() => _directory.Dispose();

    private AnalysisDialogViewModel Dialog(UserSettings? settings = null) =>
        new(new CodeAnalyzerCatalog([_files, _folders]), settings ?? new UserSettings(), _dialogs);

    [Fact]
    public void ParDefaut_PremierLangageOptionsParDefautEtOptimisation()
    {
        var dialog = Dialog();

        Assert.Same(_files, dialog.Analyzer);
        Assert.True(dialog.HasSeveralAnalyzers);
        Assert.Equal(string.Empty, dialog.SourcePath);
        Assert.True(dialog.OptimizeAfterAnalysis);
        Assert.Equal("Options Fichiers", dialog.OptionsTitle);
        Assert.Equal("Source Fichiers (*.faux;Projet.txt)", dialog.SourceHint);
        Assert.True(Assert.IsType<ToggleOptionViewModel>(dialog.Options[0]).IsChecked);
        Assert.Equal("haut", Assert.IsType<ChoiceOptionViewModel>(dialog.Options[1]).Selected.Key);
    }

    [Fact]
    public void ReprendLesDerniersChoix()
    {
        var dialog = Dialog(new UserSettings
        {
            LastAnalyzerId = "dossiers",
            OptimizeAfterAnalysis = false,
            AnalysisOptions = new Dictionary<string, IReadOnlyDictionary<string, string>>
            {
                ["dossiers"] = new Dictionary<string, string> { ["detail"] = "false", ["niveau"] = "bas" }
            },
            RecentItems =
            [
                RecentItem.ForDiagram(@"C:\a.json"),
                new RecentItem { Kind = RecentItemKind.Analysis, Path = @"C:\autre.faux", AnalyzerId = "fichiers" },
                new RecentItem { Kind = RecentItemKind.Analysis, Path = @"C:\Depot", AnalyzerId = "dossiers" },
            ]
        });

        Assert.Same(_folders, dialog.Analyzer);
        Assert.Equal(@"C:\Depot", dialog.SourcePath);
        Assert.False(dialog.OptimizeAfterAnalysis);
        Assert.Equal("Source Dossiers (dossier)", dialog.SourceHint);
        Assert.False(((ToggleOptionViewModel)dialog.Options[0]).IsChecked);
        Assert.Equal([false, true], ((ChoiceOptionViewModel)dialog.Options[1]).Choices.Select(choice => choice.IsSelected));
    }

    [Fact]
    public void SourceDUnAutreLangage_ChangeLeLangageEtSesOptions()
    {
        var dialog = Dialog(new UserSettings { LastAnalyzerId = "dossiers" });
        Assert.Same(_folders, dialog.Analyzer);

        dialog.SourcePath = @"C:\Depot\Projet.txt";

        Assert.Same(_files, dialog.Analyzer);
        Assert.Equal(@"C:\Depot\Projet.txt", dialog.SourcePath);
    }

    [Fact]
    public void Parcourir_SelecteurDeFichierOuDeDossierSelonLeLangage()
    {
        var dialog = Dialog();
        _dialogs.OpenResults.Enqueue(@"C:\Depot\a.faux");
        dialog.BrowseCommand.Execute(null);
        Assert.Equal(["Source Fichiers (*.faux;Projet.txt)|*.faux;Projet.txt"], _dialogs.OpenFileFilters);
        Assert.Equal(@"C:\Depot\a.faux", dialog.SourcePath);

        dialog.Analyzer = _folders;
        _dialogs.OpenFolderResults.Enqueue(_directory.Path);
        dialog.BrowseCommand.Execute(null);
        Assert.Equal(_directory.Path, dialog.SourcePath);
        Assert.Same(_folders, dialog.Analyzer);
    }

    [Fact]
    public void Valider_MessagesExacts()
    {
        var dialog = Dialog();
        var missing = Path.Combine(_directory.Path, "absent.faux");
        var other = Path.Combine(_directory.Path, "texte.doc");
        File.WriteAllText(other, "x");

        Assert.Equal("Choisissez la source à analyser.", dialog.TryAccept());
        dialog.SourcePath = other;
        Assert.Equal("« texte.doc » n’est pas pris en charge par l’analyse Fichiers (*.faux, Projet.txt).", dialog.TryAccept());
        dialog.SourcePath = missing;
        Assert.Equal($"Le fichier « {missing} » est introuvable.", dialog.TryAccept());
        dialog.Analyzer = _folders;
        dialog.SourcePath = Path.Combine(_directory.Path, "absent");
        Assert.Equal($"Le dossier « {Path.Combine(_directory.Path, "absent")} » est introuvable.", dialog.TryAccept());
        Assert.Null(dialog.Result);
    }

    [Fact]
    public void Valider_DemandeEtParametresAMemoriser()
    {
        var source = Path.Combine(_directory.Path, "Exemple.faux");
        File.WriteAllText(source, "x");
        var dialog = Dialog(new UserSettings
        {
            AnalysisOptions = new Dictionary<string, IReadOnlyDictionary<string, string>>
            {
                ["dossiers"] = new Dictionary<string, string> { ["detail"] = "false" }
            }
        });
        dialog.SourcePath = $"\"{source}\"";
        ((ChoiceOptionViewModel)dialog.Options[1]).Selected = FakeCodeAnalyzer.Level.Choices[1];
        dialog.OptimizeAfterAnalysis = false;

        Assert.Null(dialog.TryAccept());

        Assert.Equal((_files, source, false), (dialog.Result!.Analyzer, dialog.Result.SourcePath, dialog.Result.Optimize));
        Assert.Equal(new Dictionary<string, string> { ["detail"] = "true", ["niveau"] = "bas" }, dialog.Result.Options);
        Assert.Equal("fichiers", dialog.UpdatedSettings!.LastAnalyzerId);
        Assert.False(dialog.UpdatedSettings.OptimizeAfterAnalysis);
        Assert.Equal(["dossiers", "fichiers"], dialog.UpdatedSettings.AnalysisOptions.Keys.Order());
    }
}
