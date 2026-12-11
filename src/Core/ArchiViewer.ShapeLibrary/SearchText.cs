using System.Globalization;
using System.Text;

namespace ArchiViewer.ShapeLibrary;

/// <summary>Normalisation d’un texte de recherche : minuscules, sans accents.</summary>
internal static class SearchText
{
    public static string Normalize(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                builder.Append(char.ToLowerInvariant(character));
        }

        return builder.ToString();
    }

    public static IEnumerable<string> Words(string search) =>
        Normalize(search).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
}
