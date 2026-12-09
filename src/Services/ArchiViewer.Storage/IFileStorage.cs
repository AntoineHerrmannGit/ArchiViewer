namespace ArchiViewer.Storage;

/// <summary>Accès aux fichiers. Toute écriture passe par un fichier temporaire : une coupure ne laisse jamais de fichier tronqué.</summary>
public interface IFileStorage
{
    bool Exists(string path);

    /// <summary>Lit un fichier texte (UTF-8, avec ou sans BOM).</summary>
    string ReadAllText(string path);

    /// <summary>Lit un fichier binaire.</summary>
    byte[] ReadAllBytes(string path);

    /// <summary>Écrit un fichier texte en UTF-8 sans BOM, en remplaçant atomiquement l’ancien contenu.</summary>
    void WriteAllText(string path, string content);

    /// <summary>Écrit un fichier via <paramref name="write"/>, en remplaçant atomiquement l’ancien contenu.</summary>
    void Write(string path, Action<Stream> write);
}
