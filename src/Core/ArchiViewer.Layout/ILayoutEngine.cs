using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Layout;

/// <summary>
/// Moteur de mise en page : calcule une nouvelle position pour les formes d’un document.
/// Le moteur ne modifie pas le document ; le résultat est appliqué par l’éditeur, en une seule
/// entrée d’historique, et les réglages de tracé des liens sont alors réinitialisés.
/// </summary>
public interface ILayoutEngine
{
    /// <summary>Identifiant stable, par exemple « layered ».</summary>
    string Id { get; }

    /// <summary>Nom affiché à l’utilisateur.</summary>
    string DisplayName { get; }

    /// <summary>Calcule les positions (coin supérieur gauche) des formes.</summary>
    /// <exception cref="LayoutException">La mise en page est impossible.</exception>
    LayoutResult Compute(DiagramDocument document, CancellationToken cancellationToken = default);
}
