namespace ArchiViewer.Domain.Diagrams;

/// <summary>Dépendance circulaire : formes parcourues dans le sens des dépendances, la première répétée à la fin.</summary>
public sealed record DependencyCycle(IReadOnlyList<DiagramNode> Nodes)
{
    /// <summary>« A → B → C → A », d’après la première ligne du titre de chaque forme.</summary>
    public string Description => string.Join(" → ", Nodes.Select(Name));

    private static string Name(DiagramNode node)
    {
        var title = node.Title.Split('\n')[0].Trim();
        return title.Length > 0 ? title : "(sans titre)";
    }
}
