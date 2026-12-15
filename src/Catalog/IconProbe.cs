using System.Net.Http;
using Labs626.UrPlug.Net;

namespace Labs626.UrPlug.Catalog;

public static class IconProbe
{
    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    /// <summary>The plugin's icon.png bytes, or null on any failure or when the bytes are not a PNG.</summary>
    public static async Task<byte[]?> FetchAsync(HttpClient http, Uri installUrl, CancellationToken ct)
    {
        try
        {
            var body = await UrPlugHttp.GetCappedAsync(http, new Uri(installUrl, "icon.png"), UrPlugHttp.IconCap, ct)
                .ConfigureAwait(false);
            return IsPng(body) ? body : null;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static bool IsPng(ReadOnlySpan<byte> bytes) => bytes.StartsWith(PngSignature);
}
