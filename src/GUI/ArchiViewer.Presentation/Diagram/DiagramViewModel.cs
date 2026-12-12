using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing;
using ArchiViewer.Editing.Changes;
using ArchiViewer.Editing.Layers;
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
        AddRectangleCommand = new RelayCommand(() => AddNode(DiagramShapeKind.Rectangle));
        AddEllipseCommand = new RelayCommand(() => AddNode(DiagramShapeKind.Ellipse));
        AddDiamondCommand = new RelayCommand(() => AddNode(DiagramShapeKind.Diamond));
        AddTextCommand = new RelayCommand(() => AddNode(DiagramShapeKind.Text));
        AddNoteCommand = new RelayCommand(() => AddNode(DiagramShapeKind.Note));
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
    public RelayCommand AddRectangleCommand { get; }
    public RelayCommand AddEllipseCommand { get; }
    public RelayCommand AddDiamondCommand { get; }
    public RelayCommand AddTextCommand { get; }
    public RelayCommand AddNoteCommand { get; }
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

    // ----- Zoom et canevas -----

    public double Zoom
    {
        get => _zoom;
        private set
        {
            if (SetProperty(ref _zoom, value))
                OnPropertyChanged(nameof(ZoomText));
        }
    }

    public string ZoomText => Zoom.ToString("P0", CultureInfo.CurrentCulture);

    public double CanvasWidth
    {
        get => _canvasWidth;
        private set => SetProperty(ref _canvasWidth, value);
    }

    public double CanvasHeight
    {
        get => _canvasHeight;
        private set => SetProperty(ref _canvasHeight, value);
    }

    public Size2D CanvasSize => new(CanvasWidth, CanvasHeight);

    /// <summary>Centre de la zone visible, en coordonnées du canevas (tenu à jour par la vue).</summary>
    public Point2D ViewportCenter { get; set; } = new(CanvasExtent.InitialWidth / 2, CanvasExtent.InitialHeight / 2);

    /// <summary>Rectangle de sélection en cours, ou null.</summary>
    public Rect2D? MarqueeBounds
    {
        get => _marqueeBounds;
        private set
        {
            if (SetProperty(ref _marqueeBounds, value))
                OnPropertyChanged(nameof(IsMarqueeVisible));
        }
    }

    /// <summary>Le rectangle n’apparaît qu’au-delà de 3 pixels.</summary>
    public bool IsMarqueeVisible => MarqueeBounds is { } bounds && (bounds.Width > 3 || bounds.Height > 3);

    /// <summary>Applique un zoom borné entre 25 % et 250 %, arrondi au centième ; renvoie le zoom retenu.</summary>
    public double SetZoom(double zoom)
    {
        Zoom = Math.Clamp(Math.Round(zoom, 2), MinimumZoom, MaximumZoom);
        return Zoom;
    }

    /// <summary>
    /// Agrandit le canevas ; la place ajoutée à gauche ou en haut décale tout le diagramme
    /// (historique et geste en cours compris).
    /// </summary>
    public void ExpandCanvas(CanvasGrowth growth)
    {
        if (growth.IsEmpty)
            return;

        CanvasWidth += growth.PrependX + growth.AppendX;
        CanvasHeight += growth.PrependY + growth.AppendY;
        if (growth.PrependX == 0 && growth.PrependY == 0)
            return;

        var shift = new Vector2D(growth.PrependX, growth.PrependY);
        Editor.TranslateAll(shift.X, shift.Y);
        _gesture = _gesture.Translate(shift);
        if (MarqueeBounds is { } marquee)
            MarqueeBounds = marquee with { X = marquee.X + shift.X, Y = marquee.Y + shift.Y };
        ShiftLinePreview(shift);
        ViewportCenter += shift;
    }

    /// <summary>Fixe la taille du canevas (bouton « ajuster », nouveau document).</summary>
    public void SetCanvasSize(double width, double height)
    {
        CanvasWidth = width;
        CanvasHeight = height;
    }

    public void ResetCanvasExtent() => SetCanvasSize(CanvasExtent.InitialWidth, CanvasExtent.InitialHeight);

    /// <summary>Point à placer au centre de la vue : centre moyen des formes, ou centre du canevas.</summary>
    public Point2D GetRecenterPoint()
    {
        var nodes = Editor.Document.Nodes;
        return nodes.Count == 0
            ? new Point2D(CanvasWidth / 2, CanvasHeight / 2)
            : new Point2D(nodes.Average(node => node.X + node.Width / 2), nodes.Average(node => node.Y + node.Height / 2));
    }

    public void RequestRecenter() => RecenterRequested?.Invoke(this, EventArgs.Empty);

    // ----- Formes -----

    public void AddNode(DiagramShapeKind shape)
    {
        FinishTitleEdit(commit: true);
        var node = Editor.AddNode(shape, ViewportCenter, CanvasSize);
        AfterEdit();
        SelectNode(node.Id);
        Status.Message = "Forme ajoutée";
    }

    /// <summary>
    /// Ajoute une forme préparée (modèle de bibliothèque) : au centre de la vue, en cascade, ou exactement à
    /// <paramref name="position"/> pour un glisser-déposer. Une seule entrée d’historique.
    /// </summary>
    public void AddNode(DiagramNode node, Point2D? position = null)
    {
        if (!IsEditable)
            return;

        FinishTitleEdit(commit: true);
        Editor.AddNode(node, position ?? ViewportCenter, CanvasSize, cascade: position is null);
        AfterEdit();
        SelectNode(node.Id);
        Status.Message = $"Forme ajoutée : {node.Title}";
    }

    public IReadOnlyList<DiagramNode> GetSelectedNodes() =>
        Editor.Document.Nodes.Where(node => Selection.NodeIds.Contains(node.Id)).ToList();

    /// <summary>Forme dont les propriétés sont affichées : la forme principale quand une seule forme est sélectionnée.</summary>
    public DiagramNode? GetSingleSelectedNode() =>
        Selection.NodeIds.Count == 1 && Selection.PrimaryNodeId is { } id && Editor.Index.TryGetNode(id, out var node)
            ? node
            : null;

    public DiagramEdge? GetSelectedEdge() =>
        Selection.EdgeId is { } id && Editor.Index.TryGetEdge(id, out var edge) ? edge : null;

    /// <summary>Formes sélectionnées si elles forment exactement un groupe, sinon vide.</summary>
    public IReadOnlyList<DiagramNode> GetSelectedGroup()
    {
        var nodes = GetSelectedNodes();
        return nodes.Count >= 2 && nodes[0].GroupId is { } groupId && nodes.All(node => node.GroupId == groupId)
            ? nodes
            : [];
    }

    /// <summary>Sélectionne la forme et tout son groupe (null : vide la sélection).</summary>
    public void SelectNode(Guid? nodeId)
    {
        if (nodeId is not { } id || !Editor.Index.ContainsNode(id))
        {
            Selection.Clear();
            return;
        }
        Selection.SelectNodes(Editor.GetGroupMembers(id).Select(node => node.Id), id);
    }

    /// <summary>Vrai s’il y a au moins une forme à sélectionner et que le diagramme est modifiable.</summary>
    public bool CanSelectAll => IsEditable && Editor.Document.Nodes.Count > 0;

    /// <summary>
    /// Tout sélectionner (Ctrl+A) : toutes les formes, donc tous les groupes entiers ; les liens suivent les formes
    /// lors d’un déplacement. La forme principale reste celle qui l’était, si elle existe.
    /// </summary>
    public void SelectAll()
    {
        if (!CanSelectAll)
            return;

        FinishTitleEdit(commit: true);
        var primary = Selection.PrimaryNodeId is { } current && Editor.Index.ContainsNode(current)
            ? current
            : Editor.Document.Nodes[^1].Id;
        Selection.SelectNodes(Editor.Document.Nodes.Select(node => node.Id), primary);
        var count = Editor.Document.Nodes.Count;
        Status.Message = count == 1 ? "1 forme sélectionnée" : $"{count} formes sélectionnées";
    }

    public void SelectEdge(Guid edgeId)
    {
        if (Editor.Index.ContainsEdge(edgeId))
            Selection.SelectEdge(edgeId);
    }

    /// <summary>Ajoute ou retire tout le groupe de la forme (Ctrl+clic).</summary>
    public void ToggleNodeSelection(Guid nodeId)
    {
        var members = Editor.GetGroupMembers(nodeId).Select(node => node.Id).ToList();
        if (members.Count == 0)
            return;

        var selected = Selection.NodeIds.ToHashSet();
        Guid? primary = Selection.PrimaryNodeId;
        if (members.All(selected.Contains))
        {
            selected.ExceptWith(members);
            if (primary is { } current && !selected.Contains(current))
                primary = Editor.Document.Nodes.LastOrDefault(node => selected.Contains(node.Id))?.Id;
        }
        else
        {
            selected.UnionWith(members);
            primary = nodeId;
        }
        Selection.SelectNodes(selected, primary);
    }

    public void DeleteSelection()
    {
        FinishTitleEdit(commit: true);
        var nodeIds = Selection.NodeIds.ToList();
        if (nodeIds.Count == 0)
        {
            if (Selection.EdgeId is not { } edgeId)
                return;
            DeleteEdge(edgeId);
            return;
        }

        Selection.Clear();
        Editor.DeleteNodes(nodeIds);
        AfterEdit("Forme supprimée");
    }

    public void DeleteEdge(Guid edgeId)
    {
        if (!Editor.DeleteEdge(edgeId))
            return;
        AfterEdit("Lien supprimé");
    }

    public void GroupSelection()
    {
        var nodeIds = Selection.NodeIds.ToList();
        if (nodeIds.Count < 2)
            return;

        Editor.Group(nodeIds);
        AfterEdit("Formes groupées — elles se déplacent ensemble");
        RaiseSelectionChanged();
    }

    public void UngroupSelection()
    {
        if (!Editor.Ungroup(Selection.NodeIds.ToList()))
            return;

        AfterEdit("Groupes dissociés");
        RaiseSelectionChanged();
    }

    /// <summary>Éléments sélectionnés dans l’empilement des plans.</summary>
    public IReadOnlyList<LayerEntry> GetSelectedLayerEntries() =>
        Editor.GetLayerEntries()
            .Where(entry => entry.IsEdge ? Selection.EdgeId == entry.Id : Selection.NodeIds.Contains(entry.Id))
            .ToList();

    /// <summary>Place la sélection à une position de l’empilement (int.MaxValue : premier plan).</summary>
    public void MoveSelectionToLayer(int position)
    {
        var entries = GetSelectedLayerEntries();
        if (entries.Count == 0 || !Editor.MoveToLayer(entries, position))
            return;

        AfterEdit("Ordre des plans modifié");
        RaiseSelectionChanged();
    }

    /// <summary>Nom du fichier de la dernière image intégrée à la forme sélectionnée (effacé au changement de sélection).</summary>
    public string? EmbeddedImageFileName { get; private set; }

    private bool CanChooseImage() => GetSingleSelectedNode() is { IsText: false };

    /// <summary>Intègre une image à la forme sélectionnée ; renvoie le nom du fichier choisi.</summary>
    public string? ChooseImage()
    {
        if (GetSingleSelectedNode() is not { IsText: false } node)
            return null;

        var path = _dialogs.ShowOpenFile(
            "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|Tous les fichiers|*.*", "Choisir une image");
        if (path is null)
            return null;

        try
        {
            var data = _images.Load(path);
            EmbeddedImageFileName = Path.GetFileName(path);
            Editor.SetImage(node.Id, data);
            AfterEdit("Image intégrée à la forme");
            return Path.GetFileName(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _dialogs.ShowError($"Impossible de charger cette image : {exception.Message}", "ArchiViewer");
            return null;
        }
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

    // ----- Édition du titre sur place -----

    public NodeViewModel? EditingNode => _editingNode;

    public void BeginTitleEdit(Guid nodeId) => BeginTextEdit(nodeId, body: false);

    /// <summary>Édition sur place de la zone de texte d’une note (sans effet pour une autre forme).</summary>
    public void BeginBodyEdit(Guid nodeId)
    {
        if (Editor.Index.TryGetNode(nodeId, out var node) && node.IsNote)
            BeginTextEdit(nodeId, body: true);
    }

    private void BeginTextEdit(Guid nodeId, bool body)
    {
        if (_editingNode is not null || !_nodes.TryGetValue(nodeId, out var node))
            return;

        _editingNode = node;
        _editingBody = body;
        _editingOriginalTitle = body ? node.Body : node.Title;
        node.SetEditingTextSilently(_editingOriginalTitle);
        if (body)
            node.IsEditingBody = true;
        else
            node.IsEditingTitle = true;
        OnPropertyChanged(nameof(EditingNode));
    }

    /// <summary>
    /// Termine l’édition sur place (titre, ou zone de texte d’une note) : Entrée (Ctrl+Entrée pour la zone de texte)
    /// ou perte du focus valident, Échap annule.
    /// </summary>
    public void FinishTitleEdit(bool commit)
    {
        if (_editingNode is not { } node)
            return;

        var text = commit ? node.EditingText : _editingOriginalTitle;
        var original = _editingOriginalTitle;
        var body = _editingBody;
        StopTextEdit(node);
        if (body)
            Editor.PreviewNodeBody(node.Id, text);
        else
            Editor.PreviewNodeTitle(node.Id, text);
        if (text != original)
        {
            Editor.Commit();
            AfterEdit();
        }
    }

    private void CancelTitleEditWithoutHistory()
    {
        if (_editingNode is { } node)
            StopTextEdit(node);
    }

    private void StopTextEdit(NodeViewModel node)
    {
        _editingNode = null;
        _editingBody = false;
        node.IsEditingTitle = false;
        node.IsEditingBody = false;
        OnPropertyChanged(nameof(EditingNode));
    }

    private void OnTitleEdited(NodeViewModel node, string text)
    {
        if (!ReferenceEquals(_editingNode, node))
            return;
        if (_editingBody)
            Editor.PreviewNodeBody(node.Id, text);
        else
            Editor.PreviewNodeTitle(node.Id, text);
    }

    // ----- Synchronisation avec le document -----

    private void OnEditorChanged(object? sender, DiagramChangedEventArgs change)
    {
        if (change.DocumentReplaced)
        {
            RebuildItems();
        }
        else
        {
            foreach (var nodeId in change.NodeIds)
                SyncNode(nodeId);
            foreach (var edgeId in change.EdgeIds)
                SyncEdge(edgeId);
            if (change.LayersChanged)
            {
                foreach (var item in Items)
                    item.UpdateZIndex();
            }
        }

        Selection.Prune(Editor.Index.ContainsNode, Editor.Index.ContainsEdge);
        DocumentChanged?.Invoke(this, change);
    }

    private void RebuildItems()
    {
        _editingNode = null;
        _nodes.Clear();
        _edges.Clear();
        Items.Clear();
        foreach (var edge in Editor.Document.Edges)
            AddEdgeItem(edge);
        foreach (var node in Editor.Document.Nodes)
            AddNodeItem(node);
        ApplySelectionFlags();
    }

    private void SyncNode(Guid nodeId)
    {
        var exists = Editor.Index.TryGetNode(nodeId, out var node);
        if (_nodes.TryGetValue(nodeId, out var item))
        {
            if (exists && ReferenceEquals(item.Node, node))
            {
                item.Refresh();
                return;
            }
            _nodes.Remove(nodeId);
            Items.Remove(item);
        }
        if (exists)
            AddNodeItem(node!).IsSelected = Selection.NodeIds.Contains(nodeId);
    }

    private void SyncEdge(Guid edgeId)
    {
        var exists = Editor.Index.TryGetEdge(edgeId, out var edge);
        if (_edges.TryGetValue(edgeId, out var item))
        {
            if (exists && ReferenceEquals(item.Edge, edge))
            {
                item.Update(Editor.GetEdgeShape(edgeId));
                return;
            }
            _edges.Remove(edgeId);
            Items.Remove(item);
        }
        if (exists)
            AddEdgeItem(edge!).IsSelected = Selection.EdgeId == edgeId;
    }

    private NodeViewModel AddNodeItem(DiagramNode node)
    {
        NodeViewModel? item = null;
        item = new NodeViewModel(node, Appearance, text => OnTitleEdited(item!, text));
        item.Refresh();
        _nodes.Add(node.Id, item);
        Items.Add(item);
        return item;
    }

    private EdgeViewModel AddEdgeItem(DiagramEdge edge)
    {
        var item = new EdgeViewModel(edge);
        item.Update(Editor.GetEdgeShape(edge.Id));
        _edges.Add(edge.Id, item);
        Items.Add(item);
        return item;
    }

    public bool TryGetNodeItem(Guid nodeId, out NodeViewModel item) => _nodes.TryGetValue(nodeId, out item!);

    public bool TryGetEdgeItem(Guid edgeId, out EdgeViewModel item) => _edges.TryGetValue(edgeId, out item!);

    private void OnSelectionChanged()
    {
        EmbeddedImageFileName = null;
        ApplySelectionFlags();
        RaiseSelectionChanged();
    }

    private void RaiseSelectionChanged()
    {
        GroupCommand.NotifyCanExecuteChanged();
        UngroupCommand.NotifyCanExecuteChanged();
        ChooseImageCommand.NotifyCanExecuteChanged();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplySelectionFlags()
    {
        foreach (var node in _nodes.Values)
            node.IsSelected = Selection.NodeIds.Contains(node.Id);
        foreach (var edge in _edges.Values)
            edge.IsSelected = Selection.EdgeId == edge.Id;
    }

    private void OnAppearanceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DiagramAppearance.IsDarkMode) or nameof(DiagramAppearance.DiagramFontFamily) or null or "")
        {
            foreach (var node in _nodes.Values)
                node.Refresh();
            foreach (var edge in _edges.Values)
                edge.Refresh();
        }
    }
}
