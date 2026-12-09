using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.Tests.Support;

/// <summary>Chargeur d’images factice.</summary>
public sealed class FakeImageLoader : IImageLoader
{
    public byte[] Data { get; set; } = [1, 2, 3];
    public Exception? Failure { get; set; }

    public byte[] Load(string path) => Failure is { } failure ? throw failure : Data;
}
