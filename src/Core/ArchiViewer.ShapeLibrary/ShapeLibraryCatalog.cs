namespace ArchiViewer.ShapeLibrary;

/// <summary>Catalogue alimenté par les bibliothèques enregistrées ; les identifiants doivent être uniques.</summary>
public sealed class ShapeLibraryCatalog : IShapeLibraryCatalog
{
    private readonly Dictionary<string, ShapeTemplate> _templates = new(StringComparer.OrdinalIgnoreCase);

    public ShapeLibraryCatalog(IEnumerable<IShapeLibrary> libraries)
    {
        Libraries = libraries.OrderBy(library => library.Order).ThenBy(library => library.Name, StringComparer.CurrentCulture).ToArray();
        var duplicate = Libraries.GroupBy(library => library.Id, StringComparer.OrdinalIgnoreCase).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
            throw new ArgumentException($"Plusieurs bibliothèques de formes portent l’identifiant « {duplicate.Key} ».", nameof(libraries));

        foreach (var template in Libraries.SelectMany(library => library.Templates))
        {
            if (!_templates.TryAdd(template.Id, template))
                throw new ArgumentException($"Plusieurs modèles de forme portent l’identifiant « {template.Id} ».", nameof(libraries));
        }
    }

    public IReadOnlyList<IShapeLibrary> Libraries { get; }

    public ShapeTemplate? Find(string templateId) => _templates.GetValueOrDefault(templateId);
}
