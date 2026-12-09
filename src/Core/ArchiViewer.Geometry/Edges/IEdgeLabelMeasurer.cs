using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Encombrement du libellé d’un lien (cadre affiché, marges comprises). L’optimiseur s’en sert pour qu’aucun
/// libellé ne recouvre une forme ni ne soit recouvert par elle. Les implémentations doivent pouvoir être appelées
/// depuis plusieurs fils à la fois : l’optimisation tourne en arrière-plan, sur plusieurs départs en parallèle.
/// </summary>
public interface IEdgeLabelMeasurer
{
    /// <summary>Taille du cadre du libellé affiché, ou null si le libellé n’est pas affiché.</summary>
    Size2D? Measure(string? label);
}
