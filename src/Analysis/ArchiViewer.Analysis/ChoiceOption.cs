namespace ArchiViewer.Analysis;

/// <summary>Choix exclusif ; valeur = clé du choix.</summary>
public sealed record ChoiceOption(string Key, string Label, IReadOnlyList<AnalysisChoice> Choices, string DefaultChoice)
    : AnalysisOption(Key, Label)
{
    public override string DefaultValue => DefaultChoice;

    public override bool IsValid(string? value) => Choices.Any(choice => choice.Key == value);
}
