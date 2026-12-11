using System.Reflection;

namespace ArchiViewer.Persistence.Interchange;

/// <summary>
/// Propriété d’un objet du diagramme échangée avec un autre format (GraphML, CSV) : son nom d’échange (nom de la
/// propriété, initiale en minuscule, comme « fillColor ») et son accès.
/// </summary>
public sealed record InterchangeProperty(string Name, PropertyInfo Property)
{
    private static readonly NullabilityInfoContext Nullability = new();

    public Type Type => Property.PropertyType;

    /// <summary>Vrai si la propriété accepte null (type nullable, ou texte déclaré « string? »).</summary>
    public bool AcceptsNull { get; } =
        Nullable.GetUnderlyingType(Property.PropertyType) is not null ||
        !Property.PropertyType.IsValueType && Nullability.Create(Property).WriteState == NullabilityState.Nullable;

    public object? Get(object target) => Property.GetValue(target);

    public void Set(object target, object? value) => Property.SetValue(target, value);
}
