using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Tests.Support;

/// <summary>Enregistrements d’optimisation fabriqués pour les tests du lecteur et du graphique.</summary>
public static class TraceBuilder
{
    /// <summary>Image : une forme placée en (x, 0), fautes graves et coût donnés.</summary>
    public static LayoutFrame Frame(int iteration, int faults, double weighted, double x = 0, string stage = "Relaxation", Guid? node = null) =>
        new(iteration, stage, new Dictionary<Guid, Point2D> { [node ?? Node] = new Point2D(x, 0) },
            new LayoutCost(faults, 0, (int)weighted / 100, weighted));

    /// <summary>Forme unique des images fabriquées par défaut.</summary>
    public static readonly Guid Node = Guid.Parse("00000000-0000-0000-0000-000000000001");

    public static LayoutTrack Track(string id, LayoutTrackKind kind, string? parent, params LayoutFrame[] frames) =>
        new(id, id, kind, parent, frames);

    /// <summary>
    /// Deux départs (le second retenu), un affinage, la finition : itérations 0 à 30, fautes 2 → 0, coût 1000 → 200.
    /// </summary>
    public static LayoutTrace TwoStarts() => new(
        [
            Track("depart-0", LayoutTrackKind.Start, null, Frame(0, 2, 1000, 0), Frame(10, 1, 800, 10), Frame(20, 1, 600, 20)),
            Track("depart-1", LayoutTrackKind.Start, null, Frame(0, 2, 1000, 0), Frame(5, 0, 900, 5), Frame(15, 0, 400, 15)),
            Track("affinage-0", LayoutTrackKind.Refinement, "depart-1", Frame(20, 0, 400, 15), Frame(25, 0, 300, 25)),
            Track("finition", LayoutTrackKind.Finish, "affinage-0", Frame(25, 0, 300, 25), Frame(30, 0, 200, 30, "Résultat")),
        ],
        ["depart-1", "affinage-0", "finition"]);
}
