namespace ArchiViewer.Layout.Layered;

/// <summary>Réglages du moteur « arbre de dépendances » (pixels, sauf mention contraire).</summary>
public sealed class LayeredLayoutOptions
{
    /// <summary>Marge autour du diagramme.</summary>
    public double Margin { get; init; } = 40;

    /// <summary>Écart horizontal minimal entre deux formes d’un même étage.</summary>
    public double NodeSpacing { get; init; } = 40;

    /// <summary>Écart horizontal minimal entre un lien qui traverse un étage et ses voisins.</summary>
    public double EdgeSpacing { get; init; } = 20;

    /// <summary>Écart vertical entre deux pistes horizontales de liens, entre deux étages.</summary>
    public double TrackSpacing { get; init; } = 14;

    /// <summary>Hauteur minimale de l’espace entre deux étages.</summary>
    public double MinFloorGap { get; init; } = 60;

    /// <summary>Nombre maximal de balayages de la réduction des croisements.</summary>
    public int MaxSweeps { get; init; } = 40;

    /// <summary>Balayages sans amélioration avant l’arrêt.</summary>
    public int PatienceSweeps { get; init; } = 6;

    /// <summary>Départs supplémentaires de la réduction des croisements, à partir d’ordres mélangés (graine fixe).</summary>
    public int ShuffledStarts { get; init; } = 24;

    /// <summary>Passes de placement horizontal (alignement sur les voisins).</summary>
    public int PlacementPasses { get; init; } = 12;

    /// <summary>Poids d’alignement d’un point de passage (lien sur plusieurs étages) ; une forme pèse 1.</summary>
    public double DummyWeight { get; init; } = 8;
}
