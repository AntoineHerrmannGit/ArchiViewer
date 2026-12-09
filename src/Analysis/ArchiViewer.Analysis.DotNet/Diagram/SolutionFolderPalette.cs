using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Analysis.DotNet.Diagram;

/// <summary>
/// Couleurs des projets selon leur dossier de solution. Chaque dossier de premier niveau reçoit une famille de la
/// palette (ordre alphabétique des dossiers, familles reprises au-delà de leur nombre). Ses sous-dossiers prennent
/// une nuance plus soutenue par niveau, sur cinq niveaux : fond de 100 à 300, contour de 300 à 500, toujours assez
/// clair pour le texte foncé. Le bleu reste aux projets à la racine de la solution ; le rouge et le graphite aux
/// projets introuvables et hors de la solution.
/// </summary>
public sealed class SolutionFolderPalette
{
    /// <summary>Nombre de niveaux de sous-dossiers distingués ; les plus profonds prennent la dernière nuance.</summary>
    public const int Depths = 5;

    /// <summary>
    /// Familles attribuées aux dossiers, dans l’ordre : les six premières sont de teintes bien distinctes, les
    /// suivantes ressemblent davantage à l’une d’elles.
    /// </summary>
    public static IReadOnlyList<ColorEnum> Families { get; } =
    [
        ColorEnum.Teal100, ColorEnum.Rose100, ColorEnum.Amber100, ColorEnum.Lavender100, ColorEnum.Lime100,
        ColorEnum.Terracotta100, ColorEnum.Cyan100, ColorEnum.Indigo100, ColorEnum.Purple100, ColorEnum.Sage100,
        ColorEnum.Orange100, ColorEnum.Yellow100,
    ];

    /// <summary>Nuances (0 = 100 … 4 = 500) du fond et du contour à chaque profondeur, de plus en plus soutenues.</summary>
    private static readonly (int Fill, int Border)[] Shades = [(0, 2), (0, 3), (1, 3), (1, 4), (2, 4)];

    private readonly Dictionary<string, ColorEnum> _families = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="folders">Dossiers de solution de tous les projets (null ou vide : racine).</param>
    public SolutionFolderPalette(IEnumerable<string?> folders)
    {
        var tops = folders
            .Select(folder => Segments(folder).FirstOrDefault())
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
        for (var index = 0; index < tops.Count; index++)
            _families[tops[index]] = Families[index % Families.Count];
    }

    /// <summary>Fond et contour d’un projet de ce dossier ; null à la racine de la solution.</summary>
    public (ColorEnum Fill, ColorEnum Border)? ColorsOf(string? folder)
    {
        var segments = Segments(folder);
        if (segments.Count == 0 || !_families.TryGetValue(segments[0], out var family))
            return null;

        var (fill, border) = Shades[Math.Min(segments.Count, Depths) - 1];
        return ((ColorEnum)((int)family + fill), (ColorEnum)((int)family + border));
    }

    private static List<string> Segments(string? folder) =>
        (folder ?? string.Empty).Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
}
