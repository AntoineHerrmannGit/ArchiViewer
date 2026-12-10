namespace ArchiViewer.Persistence.Import.Dot;

/// <summary>Élément lexical DOT et sa ligne (pour les messages d’erreur).</summary>
public sealed record DotToken(DotTokenKind Kind, string Text, int Line)
{
    /// <summary>Vrai pour un identifiant de DOT (mot, chaîne ou HTML).</summary>
    public bool IsId => Kind != DotTokenKind.Symbol;

    public bool IsSymbol(string symbol) => Kind == DotTokenKind.Symbol && Text == symbol;

    /// <summary>Vrai pour ce mot-clé non entouré de guillemets (sans tenir compte de la casse, comme Graphviz).</summary>
    public bool IsKeyword(string keyword) => Kind == DotTokenKind.Word && string.Equals(Text, keyword, StringComparison.OrdinalIgnoreCase);
}
