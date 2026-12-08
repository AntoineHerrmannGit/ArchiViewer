using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Media.Imaging;

namespace ArchiViewer.UI.Views.Rendering;

/// <summary>
/// Images décodées, mises en cache par tableau d’octets : les copies de l’historique partagent
/// les mêmes octets, donc la même image décodée.
/// </summary>
public static class ImageCache
{
    private static readonly ConditionalWeakTable<byte[], BitmapImage> Images = [];

    public static BitmapImage Get(byte[] data) => Images.GetValue(data, Decode);

    /// <summary>Décode une image (figée).</summary>
    /// <exception cref="NotSupportedException">Format non pris en charge.</exception>
    public static BitmapImage Decode(byte[] data)
    {
        using var stream = new MemoryStream(data);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }
}
