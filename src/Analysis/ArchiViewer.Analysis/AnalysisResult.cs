using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Analysis;

/// <summary>Résultat d’une analyse.</summary>
/// <param name="Document">Diagramme ordinaire, valide, prêt à ouvrir.</param>
/// <param name="Summary">Bilan court pour la barre d’état (« 14 projets, 6 paquets »).</param>
/// <param name="Warnings">Problèmes non bloquants rencontrés.</param>
public sealed record AnalysisResult(DiagramDocument Document, string Summary, IReadOnlyList<AnalysisWarning> Warnings);

/// <summary>Problème non bloquant rencontré pendant l’analyse.</summary>
/// <param name="Path">Fichier concerné.</param>
/// <param name="Message">Message destiné à l’utilisateur.</param>
public sealed record AnalysisWarning(string Path, string Message)
{
    public override string ToString() => $"{System.IO.Path.GetFileName(Path)} : {Message}";
}
