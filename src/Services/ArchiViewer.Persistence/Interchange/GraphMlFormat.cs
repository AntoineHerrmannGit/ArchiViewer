using System.Xml.Linq;

namespace ArchiViewer.Persistence.Interchange;

/// <summary>Constantes du format GraphML partagées par l’export et l’import.</summary>
public static class GraphMlFormat
{
    public static readonly XNamespace Namespace = "http://graphml.graphdrawing.org/xmlns";

    public const string FileFilter = "GraphML (*.graphml)|*.graphml";

    /// <summary>Nom d’échange du titre d’une forme : « label », reconnu par Gephi et yEd.</summary>
    public const string NodeTitleName = "label";

    /// <summary>Identifiant de clé : préfixe du domaine (« d » document, « n » forme, « e » lien) et nom d’échange.</summary>
    public static string KeyId(string domain, string name) => $"{domain}_{name}";

    /// <summary>Nom d’échange : celui de la propriété, sauf le titre d’une forme.</summary>
    public static string AttributeName(string domain, InterchangeProperty property) =>
        domain == "n" && property.Name == "title" ? NodeTitleName : property.Name;

    /// <summary>Type GraphML d’une propriété : nombres et booléens typés, tout le reste en texte.</summary>
    public static string AttributeType(Type type) => (Nullable.GetUnderlyingType(type) ?? type) switch
    {
        var t when t == typeof(double) => "double",
        var t when t == typeof(int) => "int",
        var t when t == typeof(bool) => "boolean",
        _ => "string"
    };
}
