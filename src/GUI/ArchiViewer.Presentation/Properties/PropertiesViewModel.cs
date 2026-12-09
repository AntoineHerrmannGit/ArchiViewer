using ArchiViewer.Presentation.Diagram;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Properties;

/// <summary>Panneau des propriétés : section affichée selon la sélection (forme, texte, lien ou groupe).</summary>
public sealed class PropertiesViewModel : ObservableObject
{
    public const string EmptyMessage = "Sélectionnez une forme, un lien ou un groupe pour afficher ses propriétés.";

    private readonly DiagramViewModel _diagram;
    private string _header = "PROPRIÉTÉS";
    private bool _isEmpty = true;

    public PropertiesViewModel(DiagramViewModel diagram)
    {
        _diagram = diagram;
        Shape = new ShapePropertiesViewModel(diagram);
        Edge = new EdgePropertiesViewModel(diagram);
        Group = new GroupPropertiesViewModel(diagram);
        Layer = new LayerPropertiesViewModel(diagram);
        Diagram = new DiagramPropertiesViewModel(diagram);
        diagram.SelectionChanged += (_, _) => Refresh();
        diagram.DocumentChanged += (_, _) => Refresh();
        diagram.FocusTitleRequested += (_, _) => FocusTitleRequested?.Invoke(this, EventArgs.Empty);
        Refresh();
    }

    /// <summary>La vue doit donner le focus au titre (menu « Modifier les propriétés… »).</summary>
    public event EventHandler? FocusTitleRequested;

    public ShapePropertiesViewModel Shape { get; }
    public EdgePropertiesViewModel Edge { get; }
    public GroupPropertiesViewModel Group { get; }
    public LayerPropertiesViewModel Layer { get; }
    public DiagramPropertiesViewModel Diagram { get; }

    public string Header
    {
        get => _header;
        private set => SetProperty(ref _header, value);
    }

    /// <summary>Rien n’est sélectionné : le message d’invite est affiché.</summary>
    public bool IsEmpty
    {
        get => _isEmpty;
        private set => SetProperty(ref _isEmpty, value);
    }

    public void Refresh()
    {
        Layer.Refresh();
        Diagram.Refresh();
        Shape.Refresh();
        Edge.Refresh();
        Group.Refresh();
        IsEmpty = !Shape.IsVisible && !Edge.IsVisible && !Group.IsVisible && _diagram.Selection.NodeIds.Count == 0;
        Header = Edge.IsVisible ? "PROPRIÉTÉS DU LIEN"
            : Group.IsVisible ? "PROPRIÉTÉS DU GROUPE"
            : Shape.IsVisible ? Shape.IsText ? "PROPRIÉTÉS DU TEXTE" : Shape.IsNote ? "PROPRIÉTÉS DE LA NOTE" : "PROPRIÉTÉS DE LA FORME"
            : "PROPRIÉTÉS";
    }
}
