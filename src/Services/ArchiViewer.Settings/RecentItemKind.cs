namespace ArchiViewer.Settings;

/// <summary>Nature d’un élément récent.</summary>
public enum RecentItemKind
{
    /// <summary>Fichier de diagramme (.json).</summary>
    Diagram,

    /// <summary>Source analysée (solution .NET…), reprise dans l’état de sa dernière fermeture.</summary>
    Analysis
}
