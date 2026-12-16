using System.Net.Http;
using Labs626.UrPlug.Net;

namespace Labs626.UrPlug.Catalog;

public static class IconProbe
{
    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    /// <summary>
    /// The plugin's icon.png bytes, or null on any failure or when the bytes are not a PNG. Reads the release
    /// asset first; when that fails and the install URL is a GitHub releases link, reads the repo's own
    /// icon.png from raw.githubusercontent.com instead (R3.1).
    /// </summary>
    public static async Task<byte[]?> FetchAsync(HttpClient http, Uri installUrl, CancellationToken ct)
    {
        var asset = await TryReadAsync(http, new Uri(installUrl, "icon.png"), ct).ConfigureAwait(false);
        if (asset is not null) return asset;

        var raw = RepoIconUrl(installUrl);
        return raw is null ? null : await TryReadAsync(http, raw, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// <c>https://raw.githubusercontent.com/{owner}/{repo}/HEAD/icon.png</c> for an install URL shaped
    /// <c>https://github.com/{owner}/{repo}/releases/...</c>, else null. Owner and repo are built from
    /// validated segments (letters, digits, '-', '_', '.'), never from escaped text.
    /// </summary>
    public static Uri? RepoIconUrl(Uri installUrl)
    {
        if (!GitHubRepoLink.TryParse(installUrl, out var owner, out var repo)) return null;

        return new Uri($"https://raw.githubusercontent.com/{owner}/{repo}/HEAD/icon.png");
    }

    private static async Task<byte[]?> TryReadAsync(HttpClient http, Uri url, CancellationToken ct)
    {
        try
        {
            var body = await UrPlugHttp.GetCappedAsync(http, url, UrPlugHttp.IconCap, ct).ConfigureAwait(false);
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
