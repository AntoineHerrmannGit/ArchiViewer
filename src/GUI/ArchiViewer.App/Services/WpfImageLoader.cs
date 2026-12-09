using System.IO;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.UI.Views.Rendering;

namespace ArchiViewer.App.Services;

/// <summary>Lecture d’une image : le fichier doit pouvoir être décodé.</summary>
public sealed class WpfImageLoader : IImageLoader
{
    public byte[] Load(string path)
    {
        var data = File.ReadAllBytes(path);
        try
        {
            ImageCache.Decode(data);
        }
        catch (Exception exception) when (exception is NotSupportedException or ArgumentException or FormatException or InvalidOperationException)
        {
            throw new InvalidDataException(exception.Message, exception);
        }
        return data;
    }
}
