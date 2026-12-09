using ArchiViewer.Analysis;

namespace ArchiViewer.Presentation.CodeAnalysis;

/// <summary>Choix exclusif (boutons radio).</summary>
public sealed class ChoiceOptionViewModel : AnalysisOptionViewModel
{
    private AnalysisChoice _selected;

    public ChoiceOptionViewModel(ChoiceOption option, string selectedKey) : base(option)
    {
        Choices = option.Choices.Select(choice => new ChoiceItemViewModel(this, choice)).ToArray();
        _selected = option.Choices.First(choice => choice.Key == selectedKey);
    }

    public IReadOnlyList<ChoiceItemViewModel> Choices { get; }

    public AnalysisChoice Selected
    {
        get => _selected;
        set
        {
            if (!SetProperty(ref _selected, value))
                return;
            foreach (var choice in Choices)
                choice.RaiseSelectionChanged();
        }
    }

    public override string Value => Selected.Key;
}
