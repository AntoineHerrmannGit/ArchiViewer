using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Chemin d’un lien Manhattan automatique, choisi par ses côtés de départ et d’arrivée (voir
/// <see cref="ManhattanPaths"/>) : I ou Z si les côtés se font face, L ou trois coins s’ils sont perpendiculaires, U
/// s’ils regardent du même côté, quatre coins s’ils sont opposés sans se faire face.
/// </summary>
/// <param name="Source">Côté de départ, sur la source.</param>
/// <param name="Target">Côté d’arrivée, sur la cible.</param>
public readonly record struct ManhattanPath(NodeSide Source, NodeSide Target);
