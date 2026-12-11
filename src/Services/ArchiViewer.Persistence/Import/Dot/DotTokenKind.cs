namespace ArchiViewer.Persistence.Import.Dot;

/// <summary>Nature d’un élément lexical DOT.</summary>
public enum DotTokenKind
{
    /// <summary>Identifiant ou nombre, non entouré de guillemets (les mots-clés en sont).</summary>
    Word,

    /// <summary>Chaîne entre guillemets (concaténations « + » déjà faites).</summary>
    Quoted,

    /// <summary>Chaîne HTML &lt;…&gt;.</summary>
    Html,

    /// <summary>Ponctuation : { } [ ] = ; , : et les opérateurs de lien -&gt; et --.</summary>
    Symbol
}
