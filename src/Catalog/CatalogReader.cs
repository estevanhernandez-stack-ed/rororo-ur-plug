using System.Net.Http;
using System.Text.Json;
using Labs626.UrPlug.Net;

namespace Labs626.UrPlug.Catalog;

public static class CatalogReader
{
    public const string Url = "https://github.com/estevanhernandez-stack-ed/ROROROblox/releases/latest/download/plugins-catalog.json";

    public static CatalogRead Parse(ReadOnlySpan<byte> json)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json.ToArray());
        }
        catch (JsonException ex)
        {
            throw new CatalogException("The catalog is not valid JSON.", ex);
        }

        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                throw new CatalogException("The catalog is not a list.");
            }

            var entries = new List<CatalogEntry>();
            var skipped = 0;
            foreach (var row in doc.RootElement.EnumerateArray())
            {
                var entry = ParseRow(row);
                if (entry is null) skipped++;
                else entries.Add(entry);
            }
            return new CatalogRead(entries, skipped);
        }
    }

    public static async Task<CatalogRead> FetchAsync(HttpClient http, CancellationToken ct)
    {
        var body = await UrPlugHttp.GetCappedAsync(http, new Uri(Url), UrPlugHttp.CatalogCap, ct).ConfigureAwait(false);
        return Parse(body);
    }

    private static CatalogEntry? ParseRow(JsonElement row)
    {
        if (row.ValueKind != JsonValueKind.Object) return null;

        var id = Str(row, "id");
        var name = Str(row, "name");
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name)) return null;

        if (!row.TryGetProperty("installUrl", out var urlEl) || urlEl.ValueKind != JsonValueKind.String) return null;
        var urlText = urlEl.GetString();
        if (string.IsNullOrWhiteSpace(urlText)) return null;
        if (!Uri.TryCreate(urlText, UriKind.Absolute, out var uri)
            || !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal))
        {
            return null;
        }

        if (!uri.AbsoluteUri.EndsWith('/'))
        {
            uri = new Uri(uri.AbsoluteUri + "/");
        }

        var minHost = Str(row, "minHostVersion");
        return new CatalogEntry(id!, name!, Str(row, "description") ?? "", Str(row, "publisher") ?? "",
            Str(row, "latestVersion") ?? "", uri, urlText, string.IsNullOrEmpty(minHost) ? null : minHost);
    }

    private static string? Str(JsonElement row, string name) =>
        row.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String ? el.GetString() : null;
}
