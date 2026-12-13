namespace ArchiViewer.Presentation.Diagram;

/// <summary>Nature du geste de souris en cours sur le canevas.</summary>
internal enum GestureKind
{
    None,
    MoveNodes,
    Marquee,
    MoveLabel,
    MoveEditHandle,
    Connect,
    MoveEdgeEnd
}
