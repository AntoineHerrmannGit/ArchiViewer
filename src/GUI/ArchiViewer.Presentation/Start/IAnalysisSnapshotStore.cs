using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Presentation.Start;

/// <summary>
/// États des diagrammes d’analyse mémorisés à leur fermeture, pour les reprendre depuis la page d’accueil.
/// Un état est un diagramme au format JSON habituel, rangé à côté des paramètres utilisateur.
/// </summary>
public interface IAnalysisSnapshotStore
{
    /// <exception cref="IOException">Écriture impossible.</exception>
    /// <exception cref="UnauthorizedAccessException">Accès refusé.</exception>
    void Save(Guid id, DiagramDocument document);

    /// <summary>État mémorisé, ou null s’il est absent ou illisible.</summary>
    DiagramDocument? Load(Guid id);

    /// <summary>Supprime l’état (sans erreur s’il n’existe pas).</summary>
    void Delete(Guid id);
}
