using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Labs626.UrPlug.UI;

/// <summary>Turns PNG bytes into a frozen image, which any thread may hold. Null when the bytes do not decode.</summary>
public static class IconDecoder
{
    public static ImageSource? Decode(byte[] png)
    {
        try
        {
            using var stream = new MemoryStream(png);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch
        {
            return null;
        }
    }
}
