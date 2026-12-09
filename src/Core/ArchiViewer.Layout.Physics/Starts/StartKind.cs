namespace ArchiViewer.Layout.Physics.Starts;

/// <summary>Disposition de départ d’une recherche.</summary>
internal enum StartKind
{
    /// <summary>La disposition de l’utilisateur.</summary>
    Current,

    /// <summary>Par couches, de haut en bas, dans le sens des liens.</summary>
    LayeredVertical,

    /// <summary>Par couches, de gauche à droite.</summary>
    LayeredHorizontal,

    /// <summary>En grille, dans l’ordre de la matrice d’adjacence (les familles restent contiguës).</summary>
    FamilyGrid
}
