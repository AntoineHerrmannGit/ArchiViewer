using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing.Layers;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Presentation.Diagram;

public sealed partial class DiagramViewModel
{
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
}
