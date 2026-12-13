using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>Geste en cours ; ses points de départ suivent les décalages du canevas.</summary>
internal readonly record struct Gesture(
    GestureKind Kind,
    Point2D Start,
    IReadOnlyDictionary<Guid, Point2D>? NodeStarts = null,
    Guid EdgeId = default,
    int Handle = 0,
    double StartAlong = 0,
    double StartPerpendicular = 0,
    bool Moved = false,
    Guid NodeId = default,
    EdgeAnchor? Anchor = null,
    bool IsSource = false)
{
    public Gesture Translate(Vector2D shift) => Kind == GestureKind.None
        ? this
        : this with
        {
            Start = Start + shift,
            NodeStarts = NodeStarts?.ToDictionary(pair => pair.Key, pair => pair.Value + shift)
        };
}
