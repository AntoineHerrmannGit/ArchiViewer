using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Piste d’un lien Manhattan en Z, telle que la voit <see cref="ManhattanTrackSpreading"/>.</summary>
/// <param name="Link">Indice du lien.</param>
/// <param name="Horizontal">Vrai si la piste est horizontale (jambes verticales).</param>
/// <param name="Position">Coordonnée de la piste (y si elle est horizontale).</param>
/// <param name="SpanLow">Début de la piste, le long d’elle.</param>
/// <param name="SpanHigh">Fin de la piste, le long d’elle.</param>
/// <param name="Low">Position la plus basse permise (à 12 px de la forme la plus proche).</param>
/// <param name="High">Position la plus haute permise.</param>
/// <param name="Fixed">Vrai si la piste ne peut pas bouger (coins réglés, ou pas d’espace).</param>
/// <param name="Points">Points du tracé : départ, deux coins, arrivée.</param>
/// <param name="Nodes">Formes reliées.</param>
internal sealed record TrackLane(
    int Link, bool Horizontal, double Position, double SpanLow, double SpanHigh, double Low, double High, bool Fixed,
    Point2D[] Points, Guid[] Nodes);
