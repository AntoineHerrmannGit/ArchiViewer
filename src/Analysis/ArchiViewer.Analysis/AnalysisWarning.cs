namespace ArchiViewer.Analysis;

/// <summary>Problème non bloquant rencontré pendant l’analyse.</summary>
/// <param name="Path">Fichier concerné.</param>
/// <param name="Message">Message destiné à l’utilisateur.</param>
public sealed record AnalysisWarning(string Path, string Message)
{
    public override string ToString() => $"{System.IO.Path.GetFileName(Path)} : {Message}";
}
