using System.Text;
using Labs626.UrPlug.Catalog;
using Labs626.UrPlug.Net;

namespace Labs626.UrPlug.Tests;

public class CatalogReaderTests
{
    // The five rows of RoRoRo's plugins-catalog.json (descriptions shortened).
    private const string RealRows = """
    [
      {"id":"626labs.ur-task","name":"RoRoRo Ur Task","description":"Macros.","publisher":"626Labs LLC","latestVersion":"0.13.1","installUrl":"https://github.com/estevanhernandez-stack-ed/rororo-ur-task/releases/latest/download/","minHostVersion":"1.19.0"},
      {"id":"626labs.ur-ocr","name":"RoRoRo Ur OCR","description":"Watches regions.","publisher":"626Labs LLC","latestVersion":"0.5.1","installUrl":"https://github.com/estevanhernandez-stack-ed/Ur-OCR/releases/latest/download/"},
      {"id":"626labs.ur-afk","name":"RoRoRo Ur AFK","description":"Keeps alts alive.","publisher":"626Labs LLC","latestVersion":"0.5.2","installUrl":"https://github.com/estevanhernandez-stack-ed/rororo-ur-afk/releases/latest/download/","minHostVersion":"1.8.0.0"},
      {"id":"626labs.ur-mcp","name":"RoRoRo Ur MCP","description":"Drive RoRoRo from Claude.","publisher":"626Labs LLC","latestVersion":"0.5.0","installUrl":"https://github.com/estevanhernandez-stack-ed/rororo-ur-mcp/releases/latest/download/","minHostVersion":"1.22.0"},
      {"id":"626labs.ur-score","name":"RoRoRo Ur Score","description":"A scoreboard.","publisher":"626Labs LLC","latestVersion":"0.7.0","installUrl":"https://github.com/estevanhernandez-stack-ed/Ur-Score/releases/latest/download/","minHostVersion":"1.28.0.0"}
    ]
    """;

    private static CatalogRead Parse(string json) => CatalogReader.Parse(Encoding.UTF8.GetBytes(json));

    [Fact]
    public void Five_real_rows_parse_in_order()
    {
        var read = Parse(RealRows);
        Assert.Equal(0, read.Skipped);
        Assert.Equal(new[] { "626labs.ur-task", "626labs.ur-ocr", "626labs.ur-afk", "626labs.ur-mcp", "626labs.ur-score" },
            read.Entries.Select(e => e.Id).ToArray());
        Assert.Equal("RoRoRo Ur Task", read.Entries[0].Name);
        Assert.Equal("0.13.1", read.Entries[0].LatestVersion);
        Assert.Equal("1.19.0", read.Entries[0].MinHostVersion);
        Assert.Null(read.Entries[1].MinHostVersion);
    }

    [Theory]
    [InlineData("""[42]""")]
    [InlineData("""["text"]""")]
    [InlineData("""[null]""")]
    [InlineData("""[{"name":"A","installUrl":"https://example.test/a/"}]""")]
    [InlineData("""[{"id":"a","installUrl":"https://example.test/a/"}]""")]
    [InlineData("""[{"id":"a","name":"A","installUrl":7}]""")]
    [InlineData("""[{"id":"a","name":"A"}]""")]
    [InlineData("""[{"id":"a","name":"A","installUrl":"http://example.test/a/"}]""")]
    [InlineData("""[{"id":"a","name":"A","installUrl":"a/b/"}]""")]
    [InlineData("""[{"id":5,"name":"A","installUrl":"https://example.test/a/"}]""")]
    public void A_bad_row_is_skipped_and_counted(string json)
    {
        var read = Parse(json);
        Assert.Empty(read.Entries);
        Assert.Equal(1, read.Skipped);
    }

    [Fact]
    public void Good_rows_survive_bad_neighbours()
    {
        var read = Parse("""[1,{"id":"a","name":"A","installUrl":"https://example.test/a/"},{"id":"b"}]""");
        Assert.Single(read.Entries);
        Assert.Equal(2, read.Skipped);
    }

    [Fact]
    public void A_missing_trailing_slash_is_added_and_the_text_is_kept()
    {
        var read = Parse("""[{"id":"a","name":"A","installUrl":"https://example.test/a/latest/download"}]""");
        var e = read.Entries[0];
        Assert.Equal("https://example.test/a/latest/download/", e.InstallUrl.AbsoluteUri);
        Assert.Equal("https://example.test/a/latest/download", e.InstallUrlText);
        Assert.Equal("https://example.test/a/latest/download/manifest.json", new Uri(e.InstallUrl, "manifest.json").AbsoluteUri);
    }

    [Fact]
    public void A_row_with_a_slash_keeps_its_text_unchanged()
    {
        var read = Parse(RealRows);
        Assert.Equal("https://github.com/estevanhernandez-stack-ed/Ur-OCR/releases/latest/download/", read.Entries[1].InstallUrlText);
    }

    [Fact]
    public void Missing_optional_text_defaults_to_empty()
    {
        var e = Parse("""[{"id":"a","name":"A","installUrl":"https://example.test/a/"}]""").Entries[0];
        Assert.Equal("", e.Description);
        Assert.Equal("", e.Publisher);
        Assert.Equal("", e.LatestVersion);
    }

    [Fact]
    public void A_root_object_throws()
    {
        Assert.Throws<CatalogException>(() => Parse("""{"id":"a"}"""));
    }

    [Fact]
    public void Bad_json_throws()
    {
        Assert.Throws<CatalogException>(() => Parse("[{"));
    }

    [Fact]
    public async Task Fetch_reads_the_catalog_through_the_handler()
    {
        var stub = StubHandler.Text(RealRows);
        using var http = UrPlugHttp.CreateClient(stub);
        var read = await CatalogReader.FetchAsync(http, CancellationToken.None);
        Assert.Equal(5, read.Entries.Count);
        Assert.Equal(CatalogReader.Url, stub.Requests.Single().AbsoluteUri);
    }

    [Fact]
    public async Task A_body_over_the_cap_fails()
    {
        var big = new byte[UrPlugHttp.CatalogCap + 1];
        Array.Fill(big, (byte)' ');
        using var http = UrPlugHttp.CreateClient(StubHandler.Bytes(big));
        await Assert.ThrowsAsync<UrPlugReadException>(() => CatalogReader.FetchAsync(http, CancellationToken.None));
    }
}
