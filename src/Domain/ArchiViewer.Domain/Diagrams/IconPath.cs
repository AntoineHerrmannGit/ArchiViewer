using System.Globalization;

namespace ArchiViewer.Domain.Diagrams;

/// <summary>
/// Tracé d’un logo : syntaxe des chemins SVG (commandes M L H V C S Q T A Z, absolues ou relatives), dans une boîte de
/// 24 × 24. La vérification est purement syntaxique : chaque commande reçoit un nombre complet d’arguments.
/// </summary>
public static class IconPath
{
    /// <summary>Côté de la boîte dans laquelle le logo est dessiné.</summary>
    public const double BoxSize = 24;

    /// <summary>Longueur maximale d’un tracé.</summary>
    public const int MaximumLength = 8000;

    /// <summary>Vrai si le tracé est non vide, commence par M et respecte la syntaxe.</summary>
    public static bool IsValid(string? data)
    {
        if (string.IsNullOrWhiteSpace(data) || data.Length > MaximumLength)
            return false;

        var position = 0;
        SkipSeparators(data, ref position);
        if (position >= data.Length || data[position] is not ('M' or 'm'))
            return false;

        while (true)
        {
            SkipSeparators(data, ref position);
            if (position >= data.Length)
                return true;

            var command = data[position++];
            var arity = Arity(command);
            if (arity < 0)
                return false;
            if (arity == 0)
                continue;

            // Une commande accepte plusieurs groupes d’arguments à la suite ; il en faut au moins un.
            var groups = 0;
            while (true)
            {
                SkipSeparators(data, ref position);
                if (position >= data.Length || !StartsNumber(data[position]))
                    break;
                for (var index = 0; index < arity; index++)
                {
                    SkipSeparators(data, ref position);
                    var isFlag = command is 'A' or 'a' && index is 3 or 4;
                    if (isFlag ? !ReadFlag(data, ref position) : !ReadNumber(data, ref position))
                        return false;
                }
                groups++;
            }
            if (groups == 0)
                return false;
        }
    }

    private static int Arity(char command) => char.ToUpperInvariant(command) switch
    {
        'Z' => 0,
        'H' or 'V' => 1,
        'M' or 'L' or 'T' => 2,
        'S' or 'Q' => 4,
        'C' => 6,
        'A' => 7,
        _ => -1
    };

    private static void SkipSeparators(string data, ref int position)
    {
        while (position < data.Length && (char.IsWhiteSpace(data[position]) || data[position] == ','))
            position++;
    }

    private static bool StartsNumber(char character) => char.IsAsciiDigit(character) || character is '-' or '+' or '.';

    private static bool ReadFlag(string data, ref int position)
    {
        if (position >= data.Length || data[position] is not ('0' or '1'))
            return false;
        position++;
        return true;
    }

    private static bool ReadNumber(string data, ref int position)
    {
        var start = position;
        if (position < data.Length && data[position] is '-' or '+')
            position++;
        var digits = 0;
        while (position < data.Length && char.IsAsciiDigit(data[position]))
        {
            position++;
            digits++;
        }
        if (position < data.Length && data[position] == '.')
        {
            position++;
            while (position < data.Length && char.IsAsciiDigit(data[position]))
            {
                position++;
                digits++;
            }
        }
        if (digits == 0)
            return false;
        if (position < data.Length && data[position] is 'e' or 'E')
        {
            position++;
            if (position < data.Length && data[position] is '-' or '+')
                position++;
            var exponent = 0;
            while (position < data.Length && char.IsAsciiDigit(data[position]))
            {
                position++;
                exponent++;
            }
            if (exponent == 0)
                return false;
        }
        return double.TryParse(data.AsSpan(start, position - start), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) &&
               double.IsFinite(value);
    }
}
