using System.Net.Http;
using System.Text.Json;
using Labs626.UrPlug.Net;

namespace Labs626.UrPlug.Catalog;

public sealed record PluginManifest(string Id, IReadOnlyList<string> Capabilities);

public static class ManifestReader
{
    public static PluginManifest Parse(ReadOnlySpan<byte> json)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json.ToArray());
        }
        catch (JsonException ex)
        {
            throw new UrPlugReadException("The plugin's manifest is not valid JSON.", ex);
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new UrPlugReadException("The plugin's manifest is not an object.");
            }
            if (!root.TryGetProperty("id", out var idEl) || idEl.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(idEl.GetString()))
            {
                throw new UrPlugReadException("The plugin's manifest has no id.");
            }

            var caps = new List<string>();
            if (root.TryGetProperty("capabilities", out var capsEl) && capsEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var c in capsEl.EnumerateArray())
                {
                    if (c.ValueKind == JsonValueKind.String && c.GetString() is { Length: > 0 } s) caps.Add(s);
                }
            }
            return new PluginManifest(idEl.GetString()!, caps);
        }
    }

    public static async Task<PluginManifest> FetchAsync(HttpClient http, Uri installUrl, CancellationToken ct)
    {
        var body = await UrPlugHttp.GetCappedAsync(http, new Uri(installUrl, "manifest.json"), UrPlugHttp.ManifestCap, ct)
            .ConfigureAwait(false);
        return Parse(body);
    }
}
