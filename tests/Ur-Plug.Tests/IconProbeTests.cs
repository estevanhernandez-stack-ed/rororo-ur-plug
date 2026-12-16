using System.Net.Http;
using System.Net;
using Labs626.UrPlug.Catalog;
using Labs626.UrPlug.Net;

namespace Labs626.UrPlug.Tests;

public class IconProbeTests
{
    private static readonly Uri Base = new("https://example.test/p/");

    private static byte[] Png(int total)
    {
        var b = new byte[total];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(b, 0);
        return b;
    }

    [Fact]
    public async Task A_png_is_returned()
    {
        var stub = StubHandler.Bytes(Png(64));
        using var http = UrPlugHttp.CreateClient(stub);
        var icon = await IconProbe.FetchAsync(http, Base, CancellationToken.None);
        Assert.NotNull(icon);
        Assert.Equal(64, icon!.Length);
        Assert.Equal("https://example.test/p/icon.png", stub.Requests.Single().AbsoluteUri);
    }

    [Fact]
    public async Task Not_a_png_gives_null()
    {
        using var http = UrPlugHttp.CreateClient(StubHandler.Text("<html>no</html>"));
        Assert.Null(await IconProbe.FetchAsync(http, Base, CancellationToken.None));
    }

    [Fact]
    public async Task A_404_gives_null()
    {
        using var http = UrPlugHttp.CreateClient(StubHandler.Bytes(Png(64), HttpStatusCode.NotFound));
        Assert.Null(await IconProbe.FetchAsync(http, Base, CancellationToken.None));
    }

    [Fact]
    public async Task Over_the_cap_gives_null()
    {
        using var http = UrPlugHttp.CreateClient(StubHandler.Bytes(Png(UrPlugHttp.IconCap + 1)));
        Assert.Null(await IconProbe.FetchAsync(http, Base, CancellationToken.None));
    }

    [Fact]
    public async Task Exactly_the_cap_is_accepted()
    {
        using var http = UrPlugHttp.CreateClient(StubHandler.Bytes(Png(UrPlugHttp.IconCap)));
        Assert.NotNull(await IconProbe.FetchAsync(http, Base, CancellationToken.None));
    }

    [Fact]
    public async Task A_thrown_handler_error_gives_null()
    {
        using var http = UrPlugHttp.CreateClient(new StubHandler(_ => throw new HttpRequestException("boom")));
        Assert.Null(await IconProbe.FetchAsync(http, Base, CancellationToken.None));
    }

    [Fact]
    public async Task A_cancelled_token_still_throws()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        using var http = UrPlugHttp.CreateClient(StubHandler.Bytes(Png(64)));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => IconProbe.FetchAsync(http, Base, cts.Token));
    }


    private const string Gh = "https://github.com/626Labs-Org/some-plugin/releases/latest/download/";
    private const string RawUrl = "https://raw.githubusercontent.com/626Labs-Org/some-plugin/HEAD/icon.png";

    private static StubHandler ReleaseFailsRawAnswers(byte[] raw) => new(req =>
        req.RequestUri!.Host == "raw.githubusercontent.com"
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(raw) }
            : new HttpResponseMessage(HttpStatusCode.NotFound));

    [Fact]
    public async Task A_release_asset_that_works_makes_no_second_request()
    {
        var stub = StubHandler.Bytes(Png(64));
        using var http = UrPlugHttp.CreateClient(stub);
        Assert.NotNull(await IconProbe.FetchAsync(http, new Uri(Gh), CancellationToken.None));
        Assert.Single(stub.Requests);
    }

    [Fact]
    public async Task A_release_404_falls_back_to_the_repo_icon()
    {
        var stub = ReleaseFailsRawAnswers(Png(32));
        using var http = UrPlugHttp.CreateClient(stub);
        var icon = await IconProbe.FetchAsync(http, new Uri(Gh), CancellationToken.None);
        Assert.Equal(32, icon!.Length);
        Assert.Equal(2, stub.Requests.Count);
        Assert.Equal(Gh + "icon.png", stub.Requests[0].AbsoluteUri);
        Assert.Equal(RawUrl, stub.Requests[1].AbsoluteUri);
    }

    [Fact]
    public async Task Both_reads_failing_gives_null()
    {
        using var http = UrPlugHttp.CreateClient(StubHandler.Bytes(Png(64), HttpStatusCode.NotFound));
        Assert.Null(await IconProbe.FetchAsync(http, new Uri(Gh), CancellationToken.None));
    }

    [Fact]
    public async Task A_host_that_is_not_github_makes_one_request_only()
    {
        var stub = StubHandler.Bytes(Png(64), HttpStatusCode.NotFound);
        using var http = UrPlugHttp.CreateClient(stub);
        Assert.Null(await IconProbe.FetchAsync(http, new Uri("https://example.test/o/r/releases/latest/download/"), CancellationToken.None));
        Assert.Single(stub.Requests);
    }

    [Theory]
    [InlineData("https://github.com/o/r/blob/main/")]
    [InlineData("https://github.com/o/")]
    [InlineData("https://github.com.evil.test/o/r/releases/x/")]
    [InlineData("https://github.com/o%20x/r/releases/x/")]
    [InlineData("https://github.com/o/r%2Fx/releases/x/")]
    [InlineData("https://github.com/../r/releases/x/")]
    public async Task An_odd_install_url_gets_no_fallback(string url)
    {
        var stub = StubHandler.Bytes(Png(64), HttpStatusCode.NotFound);
        using var http = UrPlugHttp.CreateClient(stub);
        Assert.Null(await IconProbe.FetchAsync(http, new Uri(url), CancellationToken.None));
        Assert.DoesNotContain(stub.Requests, r => r.Host == "raw.githubusercontent.com");
    }

    [Fact]
    public void The_github_host_matches_without_regard_to_case()
    {
        Assert.Equal(RawUrl, IconProbe.RepoIconUrl(new Uri("https://GitHub.com/626Labs-Org/some-plugin/releases/latest/download/"))!.AbsoluteUri);
    }

    [Fact]
    public async Task A_repo_icon_that_is_not_a_png_gives_null()
    {
        using var http = UrPlugHttp.CreateClient(ReleaseFailsRawAnswers(System.Text.Encoding.UTF8.GetBytes("<html>no</html>")));
        Assert.Null(await IconProbe.FetchAsync(http, new Uri(Gh), CancellationToken.None));
    }

    [Fact]
    public void IsPng_checks_the_signature()
    {
        Assert.True(IconProbe.IsPng(Png(8)));
        Assert.False(IconProbe.IsPng(new byte[] { 0x89, 0x50 }));
        Assert.False(IconProbe.IsPng(new byte[8]));
    }
}
