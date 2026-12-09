namespace ArchiViewer.Settings;

/// <summary>Position de la barre d’onglets des documents. Stockée sous la forme du texte « Top », « Left » ou « Right ».</summary>
public enum DocumentTabPlacement
{
    /// <summary>Au-dessus du canevas.</summary>
    Top,

    /// <summary>Barre verticale à gauche du canevas.</summary>
    Left,

    /// <summary>Barre verticale à droite du canevas.</summary>
    Right
}
