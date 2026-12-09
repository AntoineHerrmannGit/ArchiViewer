namespace ArchiViewer.Persistence.Migrations;

/// <summary>Convertit un JSON d’ancien format vers le format courant.</summary>
public interface IDiagramFormatConverter
{
    /// <summary>Renvoie le JSON converti, ou le texte d’origine s’il n’y avait rien à convertir.</summary>
    /// <exception cref="System.Text.Json.JsonException">Le texte n’est pas un JSON valide.</exception>
    string Convert(string json);
}
