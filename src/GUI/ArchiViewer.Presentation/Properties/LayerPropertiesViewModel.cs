using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.Presentation.Properties;

/// <summary>Plan de la sélection dans l’empilement des formes et des liens.</summary>
public sealed class LayerPropertiesViewModel(DiagramViewModel diagram) : PanelViewModel
{
    private IReadOnlyList<Option<int>> _options = [];
    private Option<int>? _selectedOption;

    /// <summary>Une position par élément du diagramme, de l’arrière-plan au premier plan.</summary>
    public IReadOnlyList<Option<int>> Options
    {
        get => _options;
        private set => SetProperty(ref _options, value);
    }

    /// <summary>Position commune des éléments sélectionnés ; null s’ils sont à des positions différentes.</summary>
    public Option<int>? SelectedOption
    {
        get => _selectedOption;
        set => Edit(ref _selectedOption, value, option =>
        {
            if (option is not null)
                diagram.MoveSelectionToLayer(option.Value);
        });
    }

    protected override void OnRefresh()
    {
        var selection = diagram.Selection;
        IsVisible = selection.EdgeId is not null || selection.NodeIds.Count > 0;
        var entries = diagram.Editor.GetLayerEntries();
        if (Options.Count != entries.Count)
            Options = Enumerable.Range(0, entries.Count).Select(index => new Option<int>(index, Labels.LayerPlan(index, entries.Count))).ToList();

        var positions = entries
            .Select((entry, index) => (entry, index))
            .Where(item => item.entry.IsEdge ? selection.EdgeId == item.entry.Id : selection.NodeIds.Contains(item.entry.Id))
            .Select(item => item.index)
            .ToList();
        SelectedOption = positions.Count > 0 && positions.All(position => position == positions[0])
            ? Options[positions[0]]
            : null;
    }
}
