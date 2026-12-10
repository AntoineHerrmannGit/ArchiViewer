using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.ShapeLibrary;

namespace ArchiViewer.Tests.Support;

/// <summary>Rendu factice des images de bibliothèque : un tableau par modèle, et la liste des modèles rendus.</summary>
public sealed class FakeShapeImageRenderer : IShapeImageRenderer
{
    private readonly Dictionary<ShapeTemplate, byte[]> _images = [];

    public List<ShapeTemplate> Rendered { get; } = [];

    public byte[] Render(ShapeTemplate template)
    {
        Rendered.Add(template);
        if (!_images.TryGetValue(template, out var image))
            _images[template] = image = [9, (byte)_images.Count];
        return image;
    }
}
