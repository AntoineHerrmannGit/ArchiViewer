using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Evaluation;

/// <summary>Tracés des liens (lignes brisées) et cadres de leurs libellés, dans l’ordre de <see cref="LayoutModel.Links"/>.</summary>
internal sealed record LinkRoutes(List<Point2D>[] Polylines, Rect2D?[] Labels);
