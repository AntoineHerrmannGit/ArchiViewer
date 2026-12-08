using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Properties;
using ArchiViewer.Presentation.Toolbox;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Documents;

/// <summary>
/// Un document ouvert dans un onglet : son canevas (avec son propre éditeur et son propre historique),
/// son panneau de propriétés et sa boîte à outils.
/// </summary>
public sealed class DocumentViewModel : ObservableObject
{
    public const string UntitledDocumentTitle = "Diagramme sans titre";

    private string? _filePath;
    private bool _isActive;

    public DocumentViewModel(DiagramViewModel diagram, PropertiesViewModel properties, ToolboxViewModel toolbox)
    {
        Diagram = diagram;
        Properties = properties;
        Toolbox = toolbox;
        diagram.Editor.HistoryChanged += (_, _) =>
        {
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
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(TabTitle));
            OnPropertyChanged(nameof(ToolTip));
        }
    }

    /// <summary>Nom du fichier sans extension, ou « Diagramme sans titre ».</summary>
    public string Title => FilePath is null ? UntitledDocumentTitle : Path.GetFileNameWithoutExtension(FilePath);

    public bool IsDirty => Diagram.Editor.IsDirty;

    /// <summary>Titre de l’onglet, suivi d’un astérisque si le document a des modifications non enregistrées.</summary>
    public string TabTitle => IsDirty ? $"{Title}*" : Title;

    /// <summary>Chemin complet, ou titre si le document n’a pas de fichier.</summary>
    public string ToolTip => FilePath ?? Title;

    /// <summary>Vrai pour l’onglet affiché.</summary>
    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    /// <summary>Document neuf, vide et jamais modifié : il peut être remplacé par un document ouvert.</summary>
    public bool IsPristine =>
        FilePath is null && !IsDirty && !Diagram.Editor.CanUndo &&
        Diagram.Editor.Document.Nodes.Count == 0 && Diagram.Editor.Document.Edges.Count == 0;
}
