using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Persistence.Import;

/// <summary>Résultat d’un import.</summary>
/// <param name="Document">Diagramme lu ; les formes sans position ont été posées en grille.</param>
/// <param name="NeedsLayout">Vrai si des formes n’avaient pas de position : une mise en page est conseillée.</param>
public sealed record DiagramImport(DiagramDocument Document, bool NeedsLayout);
