namespace ArchiViewer.Settings;

/// <summary>Stockage des paramètres utilisateur.</summary>
public interface IUserSettingsStore
{
    /// <summary>Paramètres enregistrés, ou valeurs par défaut s’il n’y en a pas.</summary>
    /// <exception cref="InvalidDataException">Le fichier existe mais est invalide.</exception>
    /// <exception cref="IOException">Erreur de lecture.</exception>
    /// <exception cref="UnauthorizedAccessException">Accès refusé.</exception>
    UserSettings Load();

    /// <summary>Enregistre les paramètres (écriture atomique).</summary>
    void Save(UserSettings settings);
}
