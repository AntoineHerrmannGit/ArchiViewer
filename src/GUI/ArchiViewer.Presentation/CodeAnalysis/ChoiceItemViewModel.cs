using ArchiViewer.Analysis;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.CodeAnalysis;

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
