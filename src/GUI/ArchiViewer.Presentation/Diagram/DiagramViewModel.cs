using System.Collections.ObjectModel;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing;
using ArchiViewer.Editing.Changes;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Presentation.Infrastructure;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>
/// Canevas du diagramme : éléments affichés, sélection, gestes à la souris (en coordonnées du canevas),
/// modes d’interaction, zoom et taille du canevas. Toutes les modifications passent par <see cref="DiagramEditor"/>.
/// </summary>
public sealed partial class DiagramViewModel : ObservableObject
{
    public const double MinimumZoom = 0.25;
    public const double MaximumZoom = 2.5;
    public const double ZoomStep = 0.1;

    private readonly Dictionary<Guid, NodeViewModel> _nodes = [];
    private readonly Dictionary<Guid, EdgeViewModel> _edges = [];
    private readonly IDialogService _dialogs;
    private readonly IImageLoader _images;

    private bool _isHandMode;
    private bool _isViewOnly;
    private bool _isConnectionMode;
    private Guid? _connectionSourceId;
    private EdgeAnchor? _connectionSourceAnchor;
    private EdgeDirection _newEdgeDirection = EdgeDirection.Forward;
    private EdgeRouting _newEdgeRouting = EdgeRouting.Straight;
    private double _zoom = 1;
    private double _canvasWidth = CanvasExtent.InitialWidth;
    private double _canvasHeight = CanvasExtent.InitialHeight;
    private Rect2D? _marqueeBounds;
    private Gesture _gesture;
    private NodeViewModel? _editingNode;
    private string _editingOriginalTitle = string.Empty;
    private bool _editingBody;

    public DiagramViewModel(
        DiagramEditor editor,
        DiagramAppearance appearance,
        StatusBarViewModel status,
        IUiTimerFactory timers,
        IDialogService dialogs,
        IImageLoader images)
    {
        Editor = editor;
        Appearance = appearance;
        Status = status;
        _dialogs = dialogs;
        _images = images;
        TextInput = new TextInputCoalescer(editor, timers);

        ToggleHandModeCommand = new RelayCommand(() => IsHandMode = !IsHandMode);
        ZoomInCommand = new RelayCommand(() => SetZoom(Zoom + ZoomStep));
        ZoomOutCommand = new RelayCommand(() => SetZoom(Zoom - ZoomStep));
        RecenterCommand = new RelayCommand(RequestRecenter);
        DeleteSelectionCommand = new RelayCommand(DeleteSelection);
        GroupCommand = new RelayCommand(GroupSelection, () => Selection.NodeIds.Count > 1);
        UngroupCommand = new RelayCommand(UngroupSelection, () => GetSelectedNodes().Any(node => node.GroupId is not null));
        StartConnectionCommand = new RelayCommand(StartConnection);
        MoveToFrontCommand = new RelayCommand(() => MoveSelectionToLayer(int.MaxValue));
        MoveToBackCommand = new RelayCommand(() => MoveSelectionToLayer(0));
        ChooseImageCommand = new RelayCommand(() => ChooseImage(), CanChooseImage);

        Selection.Changed += (_, _) => OnSelectionChanged();
        editor.Changed += OnEditorChanged;
        appearance.PropertyChanged += OnAppearanceChanged;
        RebuildItems();
    }

    public DiagramEditor Editor { get; }

    public DiagramAppearance Appearance { get; }

    public StatusBarViewModel Status { get; }

    public SelectionState Selection { get; } = new();

    /// <summary>Fin de la fusion des saisies de texte dans l’historique.</summary>
    public TextInputCoalescer TextInput { get; }

    /// <summary>Formes et liens à dessiner.</summary>
    public ObservableCollection<CanvasItemViewModel> Items { get; } = [];

    public IReadOnlyCollection<NodeViewModel> Nodes => _nodes.Values;

    public IReadOnlyCollection<EdgeViewModel> Edges => _edges.Values;

    /// <summary>Après la mise à jour des éléments à la suite d’une modification du document.</summary>
    public event EventHandler<DiagramChangedEventArgs>? DocumentChanged;

    /// <summary>La sélection a changé.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>La vue doit agrandir le canevas autour des formes puis centrer la vue sur le diagramme.</summary>
    public event EventHandler? RecenterRequested;

    /// <summary>Zone à montrer en entier (voir <see cref="RequestShowArea"/>).</summary>
    public event EventHandler<Rect2D>? ShowAreaRequested;

    /// <summary>Le canevas s’est agrandi à gauche ou en haut : tout le diagramme a été décalé d’autant.</summary>
    public event EventHandler<Vector2D>? CanvasShifted;

    /// <summary>La vue doit donner le focus au titre dans le panneau des propriétés.</summary>
    public event EventHandler? FocusTitleRequested;

    public RelayCommand ToggleHandModeCommand { get; }
    public RelayCommand ZoomInCommand { get; }
    public RelayCommand ZoomOutCommand { get; }
    public RelayCommand RecenterCommand { get; }
    public RelayCommand DeleteSelectionCommand { get; }
    public RelayCommand GroupCommand { get; }
    public RelayCommand UngroupCommand { get; }
    public RelayCommand StartConnectionCommand { get; }
    public RelayCommand MoveToFrontCommand { get; }
    public RelayCommand MoveToBackCommand { get; }
    public RelayCommand ChooseImageCommand { get; }

    // ----- Modes -----

    /// <summary>Mode main : glisser déplace la vue au lieu de sélectionner.</summary>
    public bool IsHandMode
    {
        get => _isHandMode;
        set
        {
            if (SetProperty(ref _isHandMode, value))
            {
                OnPropertyChanged(nameof(InteractionModeSymbol));
                OnPropertyChanged(nameof(InteractionModeToolTip));
            }
        }
    }

    public string InteractionModeSymbol => IsHandMode ? "✋" : "↖";

    /// <summary>
    /// Diagramme seulement regardé (relecture) : mode main permanent, sans bouton de mode ni menu contextuel.
    /// </summary>
    public bool IsViewOnly
    {
        get => _isViewOnly;
        set
        {
            if (SetProperty(ref _isViewOnly, value) && value)
                IsHandMode = true;
        }
    }

    public string InteractionModeToolTip => IsHandMode
        ? "Glisser pour déplacer le diagramme; cliquer pour basculer en mode sélection"
        : "Cliquer pour basculer en mode déplacement du diagramme";

    /// <summary>Création d’un lien en cours : clic sur la source, puis sur la cible.</summary>
    public bool IsConnectionMode
    {
        get => _isConnectionMode;
        private set => SetProperty(ref _isConnectionMode, value);
    }

    /// <summary>Sens des prochains liens créés.</summary>
    public EdgeDirection NewEdgeDirection
    {
        get => _newEdgeDirection;
        set => SetProperty(ref _newEdgeDirection, value);
    }

    /// <summary>Tracé des prochains liens créés.</summary>
    public EdgeRouting NewEdgeRouting
    {
        get => _newEdgeRouting;
        set => SetProperty(ref _newEdgeRouting, value);
    }

    // ----- Liens -----

    public void StartConnection()
    {
        FinishTitleEdit(commit: true);
        if (Selection.EdgeId is not null)
            Selection.Clear();
        _connectionSourceId = null;
        IsConnectionMode = true;
        Status.Message = "Cliquez sur la forme source, puis sur la forme cible, ou glissez de l’une à l’autre";
    }

    public void CancelConnection()
    {
        _connectionSourceId = null;
        _connectionSourceAnchor = null;
        IsConnectionMode = false;
        ClearLinePreview();
    }

    // ----- Historique et documents -----

    /// <summary>
    /// À appeler après chaque modification : arrête la fusion des saisies, puis affiche
    /// <paramref name="message"/> ou l’état d’enregistrement.
    /// </summary>
    public void AfterEdit(string? message = null, bool textInput = false)
    {
        if (textInput)
            TextInput.NotifyTextInput();
        else
            TextInput.Stop();
        Status.Message = message ?? (Editor.IsDirty ? "Modifications non enregistrées" : "Version enregistrée restaurée");
    }

    public void Undo() => RestoreHistory(Editor.Undo, "Annulation effectuée");

    public void Redo() => RestoreHistory(Editor.Redo, "Action rétablie");

    private void RestoreHistory(Func<bool> restore, string message)
    {
        FinishTitleEdit(commit: true);
        var nodeIds = Selection.NodeIds.ToHashSet();
        var primaryId = Selection.PrimaryNodeId;
        var edgeId = Selection.EdgeId;
        TextInput.Stop();
        if (!restore())
            return;

        CancelConnection();
        _gesture = default;
        MarqueeBounds = null;
        if (edgeId is { } edge && Editor.Index.ContainsEdge(edge))
        {
            Selection.SelectEdge(edge);
        }
        else
        {
            var remaining = Editor.Document.Nodes.Where(node => nodeIds.Contains(node.Id)).Select(node => node.Id).ToList();
            var primary = primaryId is { } id && remaining.Contains(id) ? id : remaining.Cast<Guid?>().FirstOrDefault();
            Selection.SelectNodes(remaining, primary);
        }
        Status.Message = Editor.IsDirty ? message : "Version enregistrée restaurée";
    }

    /// <summary>Affiche un nouveau document (nouveau ou ouvert) : canevas initial, sélection vide, vue recentrée.</summary>
    /// <summary>Document fermé : arrête la saisie en cours et se détache des services partagés.</summary>
    public void Release()
    {
        IsReleased = true;
        CloseReplay();
        LastOptimization = null;
        CancelBackgroundWork();
        CancelTitleEditWithoutHistory();
        TextInput.Stop();
        Appearance.PropertyChanged -= OnAppearanceChanged;
    }

    public void ShowDocument(DiagramDocument? document)
    {
        CancelTitleEditWithoutHistory();
        TextInput.Stop();
        CancelConnection();
        _gesture = default;
        MarqueeBounds = null;
        ResetCanvasExtent();
        Selection.Clear();
        if (document is null)
            Editor.New();
        else
            Editor.Load(document);
        RequestRecenter();
    }
}
