namespace ArchiViewer.Analysis.DotNet.Diagram;

/// <summary>Référence d’un projet vers un autre.</summary>
internal sealed record DependencyLink(DependencyItem Source, DependencyItem Target);
