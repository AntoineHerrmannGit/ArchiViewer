namespace ArchiViewer.Presentation.Toolbox;

/// <summary>Bibliothèque affichée dans la boîte à outils, réduite aux modèles qui répondent à la recherche.</summary>
public sealed record ShapeLibraryGroupViewModel(string Name, IReadOnlyList<ShapeTemplateItemViewModel> Items);
