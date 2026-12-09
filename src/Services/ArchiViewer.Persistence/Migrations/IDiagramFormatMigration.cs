using System.Text.Json.Nodes;

namespace ArchiViewer.Persistence.Migrations;

/// <summary>
/// Conversion d’un ancien format, appliquée sur le JSON brut avant la désérialisation.
/// Ajouter une conversion revient à implémenter cette interface et à l’enregistrer.
/// </summary>
public interface IDiagramFormatMigration
{
    /// <summary>Modifie le document si nécessaire ; renvoie vrai s’il a été modifié.</summary>
    bool Apply(JsonObject root);
}
