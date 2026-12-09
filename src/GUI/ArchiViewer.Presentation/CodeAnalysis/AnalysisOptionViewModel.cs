using ArchiViewer.Analysis;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.CodeAnalysis;

/// <summary>Option d’analyse affichée dans le dialogue ; la vue choisit son modèle d’après le type.</summary>
public abstract class AnalysisOptionViewModel(AnalysisOption option) : ObservableObject
{
    public AnalysisOption Option { get; } = option;
    public string Label => Option.Label;

    /// <summary>Valeur à mémoriser et à transmettre à l’analyse.</summary>
    public abstract string Value { get; }

    public static AnalysisOptionViewModel Create(AnalysisOption option, AnalysisOptionValues values) => option switch
    {
        ToggleOption toggle => new ToggleOptionViewModel(toggle, values.Get(toggle)),
        ChoiceOption choice => new ChoiceOptionViewModel(choice, values.Get(choice)),
        _ => throw new NotSupportedException($"Type d’option non pris en charge : {option.GetType().Name}")
    };
}

/// <summary>Case à cocher.</summary>
public sealed class ToggleOptionViewModel(ToggleOption option, bool isChecked) : AnalysisOptionViewModel(option)
{
    private bool _isChecked = isChecked;

    public bool IsChecked
    {
        get => _isChecked;
        set => SetProperty(ref _isChecked, value);
    }

    public override string Value => ToggleOption.Format(IsChecked);
}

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

/// <summary>Un bouton radio d’un choix exclusif.</summary>
public sealed class ChoiceItemViewModel(ChoiceOptionViewModel owner, AnalysisChoice choice) : ObservableObject
{
    public string Label => choice.Label;

    public bool IsSelected
    {
        get => owner.Selected == choice;
        set
        {
            if (value)
                owner.Selected = choice;
        }
    }

    internal void RaiseSelectionChanged() => OnPropertyChanged(nameof(IsSelected));
}
