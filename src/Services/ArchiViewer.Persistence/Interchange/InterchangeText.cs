using System.Globalization;
using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Persistence.Interchange;

/// <summary>
/// Valeurs des propriétés en texte, sans perte : nombres en culture invariante (aller-retour exact), énumérations par
/// leur nom, images en base64, points de passage « x,y x,y », points d’attache « côté:rang ». Une valeur nulle s’écrit comme un texte vide.
/// </summary>
public static class InterchangeText
{
    public static string Format(object? value) => value switch
    {
        null => string.Empty,
        string text => text,
        double number => number.ToString("R", CultureInfo.InvariantCulture),
        int number => number.ToString(CultureInfo.InvariantCulture),
        bool flag => flag ? "true" : "false",
        Guid id => id.ToString(),
        Enum named => named.ToString(),
        byte[] data => Convert.ToBase64String(data),
        EdgeAnchor anchor => $"{anchor.Side}:{Format(anchor.Slot)}",
        IEnumerable<DiagramPoint> points => string.Join(' ', points.Select(point =>
            $"{Format(point.X)},{Format(point.Y)}")),
        _ => throw new NotSupportedException($"Type non échangé : {value.GetType().Name}.")
    };

    /// <summary>Lit une valeur ; un texte vide donne null pour un type qui l’accepte (et « » pour un texte).</summary>
    /// <exception cref="FormatException">La valeur n’est pas lisible pour ce type.</exception>
    public static object? Parse(string text, Type type)
    {
        var nullable = Nullable.GetUnderlyingType(type);
        var target = nullable ?? type;
        if (target == typeof(string))
            return text;
        if (text.Length == 0)
        {
            if (nullable is not null || !target.IsValueType)
                return target == typeof(List<DiagramPoint>) ? new List<DiagramPoint>() : null;
            throw new FormatException("valeur vide");
        }

        if (target == typeof(double))
            return double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        if (target == typeof(int))
            return int.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);
        if (target == typeof(bool))
            return bool.Parse(text);
        if (target == typeof(Guid))
            return Guid.Parse(text);
        if (target.IsEnum)
        {
            if (!Enum.TryParse(target, text, ignoreCase: true, out var value) || !Enum.IsDefined(target, value) ||
                char.IsAsciiDigit(text[0]) || text[0] == '-')
                throw new FormatException($"« {text} » n’est pas une valeur de {target.Name}");
            return value;
        }
        if (target == typeof(EdgeAnchor))
        {
            var parts = text.Split(':');
            if (parts.Length != 2)
                throw new FormatException($"point d’attache « {text} » invalide");
            return new EdgeAnchor((NodeSide)Parse(parts[0], typeof(NodeSide))!, (int)Parse(parts[1], typeof(int))!);
        }
        if (target == typeof(byte[]))
            return Convert.FromBase64String(text);
        if (target == typeof(List<DiagramPoint>))
        {
            return text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(pair =>
            {
                var parts = pair.Split(',');
                if (parts.Length != 2)
                    throw new FormatException($"point « {pair} » invalide");
                return new DiagramPoint((double)Parse(parts[0], typeof(double))!, (double)Parse(parts[1], typeof(double))!);
            }).ToList();
        }
        throw new NotSupportedException($"Type non échangé : {target.Name}.");
    }
}
