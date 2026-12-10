using System.Globalization;
using System.Text;

namespace ArchiViewer.Persistence.Interchange;

/// <summary>
/// Constantes du format CSV : un seul fichier, une ligne par élément, la colonne « type » dit s’il s’agit du
/// diagramme, d’une forme ou d’un lien. Les autres colonnes portent les noms d’échange des propriétés.
/// </summary>
public static class CsvFormat
{
    public const string FileFilter = "Tableau CSV (*.csv)|*.csv";

    public const char Separator = ';';

    public const string TypeColumn = "type";
    public const string IdColumn = "id";
    public const string SourceColumn = "source";
    public const string TargetColumn = "target";

    public const string DocumentType = "diagramme";
    public const string NodeType = "forme";
    public const string EdgeType = "lien";

    /// <summary>Propriété non échangée : les images (trop volumineuses pour un tableau).</summary>
    public const string ExcludedProperty = "imageData";

    /// <summary>Noms français acceptés à l’import pour les colonnes usuelles.</summary>
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal)
    {
        ["titre"] = "title", ["nom"] = "title", ["name"] = "title", ["label forme"] = "title",
        ["texte"] = "body", ["forme"] = "shape", ["largeur"] = "width", ["hauteur"] = "height",
        ["identifiant"] = IdColumn, ["cible"] = TargetColumn, ["destination"] = TargetColumn, ["origine"] = SourceColumn,
        ["libelle"] = "label", ["sens"] = "direction", ["trace"] = "routing", ["nature"] = "kind"
    };

    /// <summary>Nom de colonne normalisé : minuscules, sans accents, alias français traduits.</summary>
    public static string NormalizeColumn(string header)
    {
        var name = Simplify(header);
        return Aliases.GetValueOrDefault(name, name);
    }

    /// <summary>Type d’une ligne (« diagramme », « forme », « lien »), ou null s’il n’est pas reconnu.</summary>
    public static string? NormalizeType(string value) => Simplify(value) switch
    {
        "diagramme" or "document" or "graph" or "graphe" => DocumentType,
        "forme" or "noeud" or "node" or "shape" or "sommet" => NodeType,
        "lien" or "arete" or "edge" or "link" or "relation" => EdgeType,
        _ => null
    };

    private static string Simplify(string text)
    {
        var builder = new StringBuilder();
        foreach (var character in text.Trim().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                builder.Append(char.ToLowerInvariant(character));
        }
        return builder.ToString().Replace("œ", "oe", StringComparison.Ordinal);
    }
}
