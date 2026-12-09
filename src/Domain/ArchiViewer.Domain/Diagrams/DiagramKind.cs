namespace ArchiViewer.Domain.Diagrams;

/// <summary>Nature d’un diagramme : elle oriente le choix de l’optimiseur et les règles de validation.</summary>
public enum DiagramKind
{
    /// <summary>Dessin libre : formes et liens quelconques, cycles compris.</summary>
    Drawing,

    /// <summary>
    /// Dépendances entre projets (solution .NET, C++…) : un lien va d’un projet vers un projet dont il dépend, et
    /// aucune dépendance n’est circulaire.
    /// </summary>
    Dependencies
}
