using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Layout.Recording;

/// <summary>Image clé d’une optimisation : la disposition à un instant du calcul, et sa note.</summary>
/// <param name="Iteration">
/// Avancement du calcul, en itérations du moteur (physique : pas de relaxation et essais évalués ; arbre : ordres
/// essayés). Il ne décroît pas dans une piste ; toutes les pistes partagent la même échelle.
/// </param>
/// <param name="Stage">Étape du calcul, pour l’affichage (« Relocalisations »).</param>
/// <param name="Positions">
/// Coin supérieur gauche de chaque forme. Les coordonnées peuvent être négatives : le lecteur décale toutes les images
/// d’un même vecteur.
/// </param>
/// <param name="Cost">Note de la disposition, avec la mesure de sa piste (<see cref="LayoutTrack.Measure"/>).</param>
/// <param name="EdgeRoutes">Points de passage calculés des liens, facultatifs (même sens que <see cref="LayoutResult.EdgeRoutes"/>).</param>
public sealed record LayoutFrame(
    int Iteration,
    string Stage,
    IReadOnlyDictionary<Guid, Point2D> Positions,
    LayoutCost Cost,
    IReadOnlyDictionary<Guid, IReadOnlyList<Point2D>>? EdgeRoutes = null);
