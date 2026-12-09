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
