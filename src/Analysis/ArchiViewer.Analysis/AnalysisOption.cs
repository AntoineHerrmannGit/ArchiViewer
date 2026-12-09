namespace ArchiViewer.Analysis;

/// <summary>
/// Option d’analyse décrite par le langage et affichée par l’interface. Sa valeur est un texte, mémorisé dans les
/// paramètres de l’utilisateur.
/// </summary>
public abstract record AnalysisOption(string Key, string Label)
{
    /// <summary>Valeur utilisée quand aucune valeur valide n’est mémorisée.</summary>
    public abstract string DefaultValue { get; }

    public abstract bool IsValid(string? value);
}

/// <summary>Case à cocher ; valeur « true » ou « false ».</summary>
public sealed record ToggleOption(string Key, string Label, bool Default) : AnalysisOption(Key, Label)
{
    public override string DefaultValue => Format(Default);

    public override bool IsValid(string? value) => value is "true" or "false";

    public static string Format(bool value) => value ? "true" : "false";
}

/// <summary>Choix exclusif ; valeur = clé du choix.</summary>
public sealed record ChoiceOption(string Key, string Label, IReadOnlyList<AnalysisChoice> Choices, string DefaultChoice)
    : AnalysisOption(Key, Label)
{
    public override string DefaultValue => DefaultChoice;

    public override bool IsValid(string? value) => Choices.Any(choice => choice.Key == value);
}

/// <summary>Un choix d’une <see cref="ChoiceOption"/>.</summary>
public sealed record AnalysisChoice(string Key, string Label);
