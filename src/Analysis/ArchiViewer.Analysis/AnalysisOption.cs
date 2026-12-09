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
