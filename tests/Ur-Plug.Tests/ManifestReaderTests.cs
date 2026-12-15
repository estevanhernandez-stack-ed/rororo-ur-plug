using System.Net;
using System.Text;
using Labs626.UrPlug.Catalog;
using Labs626.UrPlug.Net;

namespace Labs626.UrPlug.Tests;

public class ManifestReaderTests
{
    private static PluginManifest Parse(string json) => ManifestReader.Parse(Encoding.UTF8.GetBytes(json));

    [Fact]
    public void Id_and_capabilities_are_read()
    {
        var m = Parse("""{"id":"x.y","capabilities":["a.b","c.d"]}""");
        Assert.Equal("x.y", m.Id);
        Assert.Equal(new[] { "a.b", "c.d" }, m.Capabilities.ToArray());
    }

    [Fact]
    public void Non_string_capability_entries_are_skipped()
    {
        var m = Parse("""{"id":"x.y","capabilities":["a.b",3,null,{"k":1},"c.d"]}""");
        Assert.Equal(new[] { "a.b", "c.d" }, m.Capabilities.ToArray());
    }

    [Fact]
    public void No_capabilities_gives_an_empty_list()
    {
        Assert.Empty(Parse("""{"id":"x.y"}""").Capabilities);
    }

    [Theory]
    [InlineData("""{"capabilities":[]}""")]
    [InlineData("""{"id":4}""")]
    [InlineData("""{"id":""}""")]
    [InlineData("""[]""")]
    [InlineData("{")]
    public void A_missing_id_or_bad_json_throws(string json)
    {
        Assert.Throws<UrPlugReadException>(() => Parse(json));
    }

    [Fact]
    public async Task Fetch_reads_manifest_json_beside_the_install_url()
    {
        var stub = StubHandler.Text("""{"id":"x.y","capabilities":["a.b"]}""");
        using var http = UrPlugHttp.CreateClient(stub);
        var m = await ManifestReader.FetchAsync(http, new Uri("https://example.test/p/download/"), CancellationToken.None);
        Assert.Equal("x.y", m.Id);
        Assert.Equal("https://example.test/p/download/manifest.json", stub.Requests.Single().AbsoluteUri);
    }

    [Fact]
    public async Task Fetch_fails_on_a_404()
    {
        using var http = UrPlugHttp.CreateClient(StubHandler.Text("", HttpStatusCode.NotFound));
        await Assert.ThrowsAsync<UrPlugReadException>(() =>
            ManifestReader.FetchAsync(http, new Uri("https://example.test/p/"), CancellationToken.None));
    }

    [Fact]
    public async Task Fetch_fails_over_the_cap()
    {
        var big = new byte[UrPlugHttp.ManifestCap + 1];
        using var http = UrPlugHttp.CreateClient(StubHandler.Bytes(big));
        await Assert.ThrowsAsync<UrPlugReadException>(() =>
            ManifestReader.FetchAsync(http, new Uri("https://example.test/p/"), CancellationToken.None));
    }
}
