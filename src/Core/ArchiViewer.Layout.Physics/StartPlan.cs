using ArchiViewer.Layout.Physics.Starts;

namespace ArchiViewer.Layout.Physics;

/// <summary>Un départ : ses réglages et sa disposition initiale.</summary>
internal sealed record StartPlan(PhysicsLayoutOptions Options, StartKind Kind);
