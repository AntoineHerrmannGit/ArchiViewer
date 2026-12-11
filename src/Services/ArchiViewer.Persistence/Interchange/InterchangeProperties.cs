using System.Reflection;
using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Persistence.Interchange;

/// <summary>
/// Propriétés échangées par les formats GraphML et CSV : toutes les propriétés modifiables du domaine, dans l’ordre
/// du JSON, sauf celles que le format porte autrement (identifiants, extrémités des liens, listes du document).
/// Une propriété ajoutée au domaine est donc échangée sans autre modification.
/// </summary>
public static class InterchangeProperties
{
    public static IReadOnlyList<InterchangeProperty> Document { get; } =
        Of<DiagramDocument>(nameof(DiagramDocument.Nodes), nameof(DiagramDocument.Edges));

    public static IReadOnlyList<InterchangeProperty> Node { get; } = Of<DiagramNode>(nameof(DiagramNode.Id));

    public static IReadOnlyList<InterchangeProperty> Edge { get; } =
        Of<DiagramEdge>(nameof(DiagramEdge.Id), nameof(DiagramEdge.SourceId), nameof(DiagramEdge.TargetId));

    private static InterchangeProperty[] Of<T>(params string[] excluded) =>
        typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.SetMethod is { IsPublic: true } && !excluded.Contains(property.Name))
            .OrderBy(property => property.MetadataToken)
            .Select(property => new InterchangeProperty(char.ToLowerInvariant(property.Name[0]) + property.Name[1..], property))
            .ToArray();
}
