using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Layout;

/// <summary>
/// Moteur de mise en page : calcule une nouvelle position pour les formes d’un document et, s’il le souhaite, le
/// tracé des liens. Le moteur ne modifie pas le document ; le résultat est appliqué par l’éditeur, en une seule
/// entrée d’historique, et les réglages de tracé des liens sans tracé calculé sont alors réinitialisés.
/// </summary>
public interface ILayoutEngine
{
    /// <summary>Identifiant stable, par exemple « layered ».</summary>
    string Id { get; }

    /// <summary>Nom affiché à l’utilisateur.</summary>
    string DisplayName { get; }

    /// <summary>Vrai si le moteur est le choix conseillé pour cette nature de diagramme (par défaut : le dessin).</summary>
    bool IsRecommendedFor(DiagramKind kind) => kind == DiagramKind.Drawing;

    /// <summary>Calcule les positions (coin supérieur gauche) des formes.</summary>
    /// <param name="document">Document à disposer ; le moteur ne le modifie pas.</param>
    /// <param name="cancellationToken">Annulation, vérifiée régulièrement.</param>
    /// <param name="progress">
    /// Avancement, facultatif. Il peut être publié depuis plusieurs fils ; il ne change jamais le résultat.
    /// </param>
    /// <param name="recording">
    /// Enregistrement demandé, facultatif : le moteur renvoie alors ses images clés dans
    /// <see cref="LayoutResult.Trace"/> (un moteur qui ne sait pas enregistrer l’ignore). Il ne change jamais le résultat.
    /// </param>
    /// <exception cref="LayoutException">La mise en page est impossible.</exception>
    LayoutResult Compute(
        DiagramDocument document,
        CancellationToken cancellationToken = default,
        IProgress<LayoutProgress>? progress = null,
        LayoutRecording? recording = null);
}
