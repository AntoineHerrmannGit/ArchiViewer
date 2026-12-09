using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Analysis;

/// <summary>Résultat d’une analyse.</summary>
/// <param name="Document">Diagramme ordinaire, valide, prêt à ouvrir.</param>
/// <param name="Summary">Bilan court pour la barre d’état (« 14 projets, 6 paquets »).</param>
/// <param name="Warnings">Problèmes non bloquants rencontrés.</param>
public sealed record AnalysisResult(DiagramDocument Document, string Summary, IReadOnlyList<AnalysisWarning> Warnings);
