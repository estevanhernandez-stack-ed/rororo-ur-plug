using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;

namespace Labs626.UrPlug.Net;

/// <summary>Ur Plug's network rules (R5.3): no cookies, five redirects, https at the end, capped bodies.</summary>
public static class UrPlugHttp
{
    public const int CatalogCap = 256 * 1024;
    public const int ManifestCap = 64 * 1024;
    public const int IconCap = 512 * 1024;

    public static SocketsHttpHandler CreateHandler() => new()
    {
        UseCookies = false,
        AllowAutoRedirect = true,
        MaxAutomaticRedirections = 5,
        ConnectTimeout = TimeSpan.FromSeconds(10),
    };

    public static HttpClient CreateClient(HttpMessageHandler handler)
    {
        var client = new HttpClient(handler, disposeHandler: false)
        {
            Timeout = TimeSpan.FromSeconds(20),
        };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("RoRoRo-UrPlug", VersionText()));
        return client;
    }

    public static string VersionText()
    {
        var v = typeof(UrPlugHttp).Assembly.GetName().Version ?? new Version(0, 0, 0, 0);
        return $"{v.Major}.{v.Minor}.{Math.Max(v.Build, 0)}";
    }

    /// <summary>
    /// GET, then require a success status and an https final address, then read the body under <paramref name="cap"/>.
    /// Every failure is a <see cref="UrPlugReadException"/>.
    /// </summary>
    internal static async Task<byte[]> GetCappedAsync(HttpClient http, Uri uri, int cap, CancellationToken ct)
    {
        try
        {
            using var response = await http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new UrPlugReadException($"The server answered {(int)response.StatusCode}.");
            }
            var finalUri = response.RequestMessage?.RequestUri;
            if (finalUri is null || !string.Equals(finalUri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal))
            {
                throw new UrPlugReadException("The answer did not come over https.");
            }
            return await BodyReader.ReadCappedAsync(response.Content, cap, ct).ConfigureAwait(false);
        }
        catch (UrPlugReadException)
        {
            throw;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException ex)
        {
            throw new UrPlugReadException("The server took too long to answer.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new UrPlugReadException("The server could not be reached.", ex);
        }
    }
}
