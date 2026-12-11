using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Décalage du point visé à chaque extrémité d’un lien, depuis le centre de la forme (ou le raccord d’un point de
/// passage). Il écarte les liens qui arriveraient au même endroit d’une forme (<see cref="EdgeEndSpreading"/>).
/// </summary>
/// <param name="Source">Décalage à la forme source.</param>
/// <param name="Target">Décalage à la forme cible.</param>
public readonly record struct EdgeEndOffsets(Vector2D Source, Vector2D Target)
{
    /// <summary>Aucun décalage : le lien vise les centres.</summary>
    public static EdgeEndOffsets None => default;

    public bool IsNone => Source.LengthSquared == 0 && Target.LengthSquared == 0;
}
