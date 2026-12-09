namespace ArchiViewer.Analysis.DotNet.Diagram;

/// <summary>Dépendance entre deux éléments (version du paquet référencé, le cas échéant).</summary>
internal sealed record DependencyLink(DependencyItem Source, DependencyItem Target, string? Version);
