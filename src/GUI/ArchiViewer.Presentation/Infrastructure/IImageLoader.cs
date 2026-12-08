namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Chargement d’une image à intégrer dans une forme.</summary>
public interface IImageLoader
{
    /// <summary>Lit le fichier et vérifie qu’il s’agit d’une image lisible.</summary>
    /// <exception cref="InvalidDataException">Le fichier n’est pas une image prise en charge.</exception>
    /// <exception cref="IOException">Erreur de lecture.</exception>
    /// <exception cref="UnauthorizedAccessException">Accès refusé.</exception>
    byte[] Load(string path);
}
