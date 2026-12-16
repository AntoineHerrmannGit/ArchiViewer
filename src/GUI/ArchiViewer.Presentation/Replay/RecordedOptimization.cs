using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Presentation.Replay;

/// <summary>Dernière optimisation d’un onglet, gardée pour la rejouer.</summary>
/// <param name="Trace">Enregistrement du moteur.</param>
/// <param name="Before">Copie du diagramme avant l’optimisation.</param>
/// <param name="EngineName">Nom du moteur (« Disposition physique »).</param>
public sealed record RecordedOptimization(LayoutTrace Trace, DiagramDocument Before, string EngineName);
