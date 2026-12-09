using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Properties;
using ArchiViewer.Presentation.Toolbox;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Documents;

/// <summary>Source d’un diagramme produit par une analyse de code, et état mémorisé à sa fermeture.</summary>
/// <param name="AnalyzerId">Langage d’analyse.</param>
/// <param name="SourcePath">Source analysée (fichier ou dossier).</param>
/// <param name="Options">Options de l’analyse.</param>
/// <param name="SnapshotId">État du diagramme mémorisé pour la page d’accueil.</param>
public sealed record AnalysisOrigin(string AnalyzerId, string SourcePath, IReadOnlyDictionary<string, string> Options, Guid SnapshotId);

/// <summary>
/// Un document ouvert dans un onglet : son canevas (avec son propre éditeur et son propre historique),
/// son panneau de propriétés et sa boîte à outils. Un onglet neuf affiche d’abord la page d’accueil.
/// </summary>
public sealed class DocumentViewModel : ObservableObject
{
    public const string UntitledDocumentTitle = "Diagramme sans titre";
    public const string StartPageTitle = "Accueil";

    private string? _filePath;
    private AnalysisOrigin? _analysis;
    private bool _showsStartPage = true;
    private bool _isActive;

    public DocumentViewModel(DiagramViewModel diagram, PropertiesViewModel properties, ToolboxViewModel toolbox)
    {
        Diagram = diagram;
        Properties = properties;
        Toolbox = toolbox;
        diagram.Editor.HistoryChanged += (_, _) =>
        {
            // Un onglet qui a un contenu ou un historique n’affiche jamais l’accueil.
            if (HasContent)
                ShowsStartPage = false;
            OnPropertyChanged(nameof(IsDirty));
            OnPropertyChanged(nameof(TabTitle));
        };
        CloseCommand = new RelayCommand(() => CloseRequested?.Invoke(this, EventArgs.Empty));
    }

    public DiagramViewModel Diagram { get; }
    public PropertiesViewModel Properties { get; }
    public ToolboxViewModel Toolbox { get; }

    /// <summary>Demande de fermeture de l’onglet, traitée par la fenêtre principale.</summary>
    public event EventHandler? CloseRequested;

    public RelayCommand CloseCommand { get; }

    /// <summary>Fichier du document, ou null s’il n’a jamais été enregistré.</summary>
    public string? FilePath
    {
        get => _filePath;
        set
        {
            if (!SetProperty(ref _filePath, value))
                return;
            RaiseTitleChanged();
        }
    }

    /// <summary>Source analysée, pour un diagramme produit par une analyse et pas encore enregistré dans un fichier.</summary>
    public AnalysisOrigin? Analysis
    {
        get => _analysis;
        set
        {
            if (SetProperty(ref _analysis, value))
                RaiseTitleChanged();
        }
    }

    /// <summary>Vrai tant que l’onglet affiche la page d’accueil plutôt que le canevas.</summary>
    public bool ShowsStartPage
    {
        get => _showsStartPage;
        set
        {
            if (SetProperty(ref _showsStartPage, value))
                RaiseTitleChanged();
        }
    }

    /// <summary>
    /// Nom du fichier sans extension, sinon nom de la source analysée, sinon « Accueil » sur la page d’accueil,
    /// sinon « Diagramme sans titre ».
    /// </summary>
    public string Title =>
        FilePath is not null ? Path.GetFileNameWithoutExtension(FilePath)
        : Analysis is not null ? Path.GetFileNameWithoutExtension(Analysis.SourcePath.TrimEnd('\\', '/'))
        : ShowsStartPage ? StartPageTitle
        : UntitledDocumentTitle;

    public bool IsDirty => Diagram.Editor.IsDirty;

    /// <summary>Titre de l’onglet, suivi d’un astérisque si le document a des modifications non enregistrées.</summary>
    public string TabTitle => IsDirty ? $"{Title}*" : Title;

    /// <summary>Chemin complet du fichier ou de la source analysée, sinon titre.</summary>
    public string ToolTip => FilePath ?? Analysis?.SourcePath ?? Title;

    /// <summary>Vrai pour l’onglet affiché.</summary>
    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    /// <summary>
    /// Document neuf, vide et jamais modifié (page d’accueil ou canevas vierge) : il peut être remplacé par un
    /// document ouvert ou analysé.
    /// </summary>
    public bool IsPristine => FilePath is null && Analysis is null && !Diagram.IsBusy && !HasContent;

    /// <summary>Formes, liens ou historique : le diagramme n’est plus vierge.</summary>
    private bool HasContent =>
        IsDirty || Diagram.Editor.CanUndo || Diagram.Editor.CanRedo ||
        Diagram.Editor.Document.Nodes.Count > 0 || Diagram.Editor.Document.Edges.Count > 0;

    private void RaiseTitleChanged()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(TabTitle));
        OnPropertyChanged(nameof(ToolTip));
    }
}
